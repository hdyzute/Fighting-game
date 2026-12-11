using System;
using System.Collections.Generic;

namespace GamePK.Combat
{
    public sealed class Match
    {
        private readonly MoveSet _p1Moves;
        private readonly MoveSet _p2Moves;
        private readonly List<CombatEvent> _events = new List<CombatEvent>(8);

        public MatchRules Rules { get; }
        public MatchState State { get; }
        public IReadOnlyList<CombatEvent> Events => _events;

        public Match() : this(MoveSet.Empty, MoveSet.Empty, MatchRules.Training)
        {
        }

        public Match(MoveSet p1Moves, MoveSet p2Moves) : this(p1Moves, p2Moves, MatchRules.Training)
        {
        }

        public Match(MoveSet p1Moves, MoveSet p2Moves, MatchRules rules)
        {
            _p1Moves = p1Moves ?? MoveSet.Empty;
            _p2Moves = p2Moves ?? MoveSet.Empty;
            Rules = rules ?? MatchRules.Training;
            State = new MatchState();
            InitializeRound(1, resetWins: true, eventTick: 0);
        }

        public void Tick(FrameInput p1Input, FrameInput p2Input)
        {
            _events.Clear();

            // 1. Ghi lịch sử phím (luôn ghi ở mọi giai đoạn).
            State.P1InputHistory.Record(p1Input);
            State.P2InputHistory.Record(p2Input);

            // 2. Đang hitstop: giảm bộ đếm, tăng Tick, dừng (không phát sự kiện, đồng hồ không giảm).
            if (State.HitstopTicks > 0)
            {
                State.HitstopTicks--;
                State.Tick++;
                return;
            }

            int currentTick = State.Tick;
            int eventTick = currentTick + 1;

            // 3. Xử lý theo giai đoạn trận đấu.
            if (State.Phase == MatchPhase.Intro)
            {
                TickIntro(currentTick, eventTick);
                State.Tick++;
                return;
            }

            if (State.Phase == MatchPhase.MatchEnd)
            {
                TickMatchEnd(eventTick);
                State.Tick++;
                return;
            }

            if (State.Phase == MatchPhase.RoundEnd || State.IsRoundOver)
            {
                TickRoundEnd(eventTick);
                State.Tick++;
                return;
            }

            // 4..9. Giai đoạn Fighting: chạy logic chiến đấu và đồng hồ.
            TickFighting(p1Input, p2Input, currentTick, eventTick);

            // 10. Tăng Tick.
            State.Tick++;
        }

        private void InitializeRound(int roundNumber, bool resetWins, int eventTick)
        {
            State.RoundNumber = roundNumber;
            if (resetWins)
            {
                State.P1RoundWins = 0;
                State.P2RoundWins = 0;
                State.MatchWinner = MatchWinner.None;
            }

            State.P1 = new FighterState(MatchState.InitialPlayer1X, 0, true);
            State.P2 = new FighterState(MatchState.InitialPlayer2X, 0, false);
            State.HitstopTicks = 0;
            State.IsRoundOver = false;
            State.RoundWinner = MatchWinner.None;
            State.TimerTicks = Rules.RoundTimeTicks;
            State.PhaseTick = 0;

            if (Rules.IntroTicks > 0)
            {
                State.Phase = MatchPhase.Intro;
                _events.Add(new CombatEvent(
                    CombatEventType.RoundStart,
                    0,
                    0,
                    AttackStrength.None,
                    0,
                    0,
                    eventTick,
                    roundNumber));
            }
            else
            {
                State.Phase = MatchPhase.Fighting;
            }
        }

        private void TickIntro(int currentTick, int eventTick)
        {
            State.PhaseTick++;
            if (State.PhaseTick >= Rules.IntroTicks)
            {
                State.Phase = MatchPhase.Fighting;
                State.PhaseTick = 0;

                // Không ăn phím tấn công bấm trước khi bắt đầu Fighting.
                FighterState p1 = State.P1;
                FighterState p2 = State.P2;
                p1.LastConsumedAttackTick = currentTick;
                p2.LastConsumedAttackTick = currentTick;
                State.P1 = p1;
                State.P2 = p2;

                _events.Add(new CombatEvent(
                    CombatEventType.Fight,
                    0,
                    0,
                    AttackStrength.None,
                    0,
                    0,
                    eventTick,
                    State.RoundNumber));
            }
        }

        private void TickFighting(FrameInput p1Input, FrameInput p2Input, int currentTick, int eventTick)
        {
            FighterState p1 = State.P1;
            FighterState p2 = State.P2;
            p1.WasHitInCurrentHitstop = false;
            p2.WasHitInCurrentHitstop = false;
            p1.WasBlockedInCurrentHitstop = false;
            p2.WasBlockedInCurrentHitstop = false;

            // 4. Cập nhật Action (đòn đánh, hitstun, di chuyển giai đoạn 1).
            UpdateActionAndVelocity(ref p1, 1, p1Input, State.P1InputHistory, _p1Moves, currentTick, eventTick);
            UpdateActionAndVelocity(ref p2, 2, p2Input, State.P2InputHistory, _p2Moves, currentTick, eventTick);

            int p1PushbackDelta = AttackSystem.ConsumePushbackDelta(ref p1);
            int p2PushbackDelta = AttackSystem.ConsumePushbackDelta(ref p2);

            int p1MoveX = p1.VelX + p1PushbackDelta;
            int p2MoveX = p2.VelX + p2PushbackDelta;

            // 5. Di chuyển (vận tốc, đẩy lùi).
            IntegrateMovement(ref p1, 1, eventTick);
            IntegrateMovement(ref p2, 2, eventTick);

            int p1X = p1.X;
            int p2X = p2.X;
            AttackSystem.ApplyPushbackWithCornerTransfer(ref p1X, ref p2X, p1PushbackDelta, p2PushbackDelta);

            // 6. Khoảng cách tối đa, đẩy nhau, giới hạn sàn.
            ApplyMaxDistanceConstraint(ref p1X, ref p2X, p1MoveX, p2MoveX);

            if (p1.Y < MoveConfig.PushMaxHeight && p2.Y < MoveConfig.PushMaxHeight)
            {
                ResolvePushboxOverlap(ref p1X, ref p2X, p1.FacingRight);
            }

            p1X = ClampToStage(p1X);
            p2X = ClampToStage(p2X);

            p1.X = p1X;
            p2.X = p2X;

            // 7 & 8. Dò trúng/đỡ, áp kết quả và kiểm tra K.O.
            HitResolver.ResolveHitsAndKO(State, ref p1, ref p2, p1Input, p2Input, eventTick, _events);

            // 9. Quay mặt: chỉ khi Standing, Crouching, JumpSquat, Landing.
            if (p1X != p2X)
            {
                bool p1IsLeft = p1X < p2X;
                if (CanUpdateFacing(p1.Action))
                {
                    p1.FacingRight = p1IsLeft;
                }

                if (CanUpdateFacing(p2.Action))
                {
                    p2.FacingRight = !p1IsLeft;
                }
            }

            State.P1 = p1;
            State.P2 = p2;

            if (State.IsRoundOver)
            {
                FinishRound(State.RoundWinner, eventTick);
                return;
            }

            State.PhaseTick++;

            if (Rules.RoundTimeTicks > 0)
            {
                if (State.TimerTicks > 0)
                {
                    State.TimerTicks--;
                }

                if (State.TimerTicks <= 0)
                {
                    State.TimerTicks = 0;
                    State.HitstopTicks = 0;

                    p1.VelX = 0;
                    p1.VelY = 0;
                    p2.VelX = 0;
                    p2.VelY = 0;
                    State.P1 = p1;
                    State.P2 = p2;

                    MatchWinner timeWinner;
                    if (p1.Health > p2.Health)
                    {
                        timeWinner = MatchWinner.Player1;
                    }
                    else if (p2.Health > p1.Health)
                    {
                        timeWinner = MatchWinner.Player2;
                    }
                    else
                    {
                        timeWinner = MatchWinner.None;
                    }

                    State.IsRoundOver = true;
                    State.RoundWinner = timeWinner;

                    _events.Add(new CombatEvent(
                        CombatEventType.TimeOver,
                        0,
                        0,
                        AttackStrength.None,
                        0,
                        0,
                        eventTick,
                        State.RoundNumber));

                    FinishRound(timeWinner, eventTick);
                }
            }
        }

        private void FinishRound(MatchWinner roundWinner, int eventTick)
        {
            int winnerPlayer;
            if (roundWinner == MatchWinner.Player1)
            {
                State.P1RoundWins++;
                winnerPlayer = 1;
            }
            else if (roundWinner == MatchWinner.Player2)
            {
                State.P2RoundWins++;
                winnerPlayer = 2;
            }
            else
            {
                State.P1RoundWins++;
                State.P2RoundWins++;
                winnerPlayer = 0;
            }

            State.Phase = MatchPhase.RoundEnd;
            State.PhaseTick = 0;

            _events.Add(new CombatEvent(
                CombatEventType.RoundWon,
                winnerPlayer,
                0,
                AttackStrength.None,
                0,
                0,
                eventTick,
                State.RoundNumber));
        }

        private void TickRoundEnd(int eventTick)
        {
            FighterState p1 = State.P1;
            FighterState p2 = State.P2;
            p1.WasHitInCurrentHitstop = false;
            p2.WasHitInCurrentHitstop = false;
            p1.WasBlockedInCurrentHitstop = false;
            p2.WasBlockedInCurrentHitstop = false;

            bool wasStillLaunching = p1.Action == FighterAction.KoLaunched || p2.Action == FighterAction.KoLaunched;

            AdvanceKoPostMatch(ref p1, 1, eventTick);
            AdvanceKoPostMatch(ref p2, 2, eventTick);

            State.P1 = p1;
            State.P2 = p2;

            // Chế độ Training (RoundEndTicks == 0): dừng hẳn sau K.O.
            if (Rules.RoundEndTicks <= 0)
            {
                return;
            }

            // Đếm RoundEndTicks tính từ sau khi người thua chạm đất (hoặc ngay lúc hết giờ).
            if (wasStillLaunching)
            {
                return;
            }

            State.PhaseTick++;
            if (State.PhaseTick < Rules.RoundEndTicks)
            {
                return;
            }

            bool p1Reached = State.P1RoundWins >= Rules.RoundsToWin;
            bool p2Reached = State.P2RoundWins >= Rules.RoundsToWin;

            if (p1Reached || p2Reached)
            {
                int winnerPlayer;
                if (p1Reached && p2Reached)
                {
                    State.MatchWinner = MatchWinner.None;
                    winnerPlayer = 0;
                }
                else if (p1Reached)
                {
                    State.MatchWinner = MatchWinner.Player1;
                    winnerPlayer = 1;
                }
                else
                {
                    State.MatchWinner = MatchWinner.Player2;
                    winnerPlayer = 2;
                }

                State.Phase = MatchPhase.MatchEnd;
                State.PhaseTick = 0;

                _events.Add(new CombatEvent(
                    CombatEventType.MatchWon,
                    winnerPlayer,
                    0,
                    AttackStrength.None,
                    0,
                    0,
                    eventTick,
                    State.RoundNumber));
                return;
            }

            InitializeRound(State.RoundNumber + 1, resetWins: false, eventTick: eventTick);
        }

        private void TickMatchEnd(int eventTick)
        {
            if (State.PhaseTick >= Rules.RematchDelayTicks && HasRematchButtonJustPressed())
            {
                InitializeRound(1, resetWins: true, eventTick: eventTick);
                return;
            }

            State.PhaseTick++;
        }

        private bool HasRematchButtonJustPressed()
        {
            return IsRematchButtonPressed(State.P1InputHistory) ||
                   IsRematchButtonPressed(State.P2InputHistory);
        }

        private static bool IsRematchButtonPressed(InputHistory history)
        {
            return history.WasPressed(InputButtons.Light, 1) ||
                   history.WasPressed(InputButtons.Medium, 1) ||
                   history.WasPressed(InputButtons.Heavy, 1);
        }

        private void AdvanceKoPostMatch(ref FighterState fighter, int playerNumber, int eventTick)
        {
            if (fighter.Action != FighterAction.KoLaunched)
            {
                return;
            }

            fighter.ActionTick++;
            fighter.Y += fighter.VelY;
            fighter.VelY -= MoveConfig.Gravity;
            fighter.X = ClampToStage(fighter.X + fighter.VelX);

            if (fighter.Y <= 0)
            {
                fighter.Y = 0;
                fighter.VelX = 0;
                fighter.VelY = 0;
                fighter.Action = FighterAction.KnockedDown;
                fighter.ActionTick = 0;

                _events.Add(new CombatEvent(
                    CombatEventType.Landed,
                    playerNumber,
                    0,
                    AttackStrength.None,
                    fighter.X,
                    0,
                    eventTick));
            }
        }

        private void UpdateActionAndVelocity(
            ref FighterState fighter,
            int playerNumber,
            FrameInput input,
            InputHistory history,
            MoveSet moveSet,
            int currentTick,
            int eventTick)
        {
            switch (fighter.Action)
            {
                case FighterAction.Airborne:
                case FighterAction.AirHitstun:
                    fighter.ActionTick++;
                    return;

                case FighterAction.Attacking:
                    if (!AttackSystem.AdvanceAttack(ref fighter))
                    {
                        UpdateGroundedAction(ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick);
                    }
                    return;

                case FighterAction.Hitstun:
                    if (!AttackSystem.AdvanceHitstun(ref fighter))
                    {
                        UpdateGroundedAction(ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick);
                    }
                    return;

                case FighterAction.Blockstun:
                    if (!AttackSystem.AdvanceBlockstun(ref fighter, input))
                    {
                        UpdateGroundedAction(ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick);
                    }
                    return;

                case FighterAction.JumpSquat:
                    if (fighter.ActionTick >= MoveConfig.JumpSquatTicks)
                    {
                        fighter.Action = FighterAction.Airborne;
                        fighter.ActionTick = 1;
                        fighter.VelX = fighter.PendingJumpVelX;
                        fighter.VelY = MoveConfig.JumpVelocity;
                        fighter.PendingJumpVelX = 0;

                        _events.Add(new CombatEvent(
                            CombatEventType.JumpStarted,
                            playerNumber,
                            0,
                            AttackStrength.None,
                            fighter.X,
                            fighter.Y,
                            eventTick));
                    }
                    else
                    {
                        fighter.ActionTick++;
                        fighter.VelX = 0;
                        fighter.VelY = 0;
                    }
                    return;

                case FighterAction.Landing:
                    if (fighter.ActionTick >= MoveConfig.LandingTicks)
                    {
                        fighter.Action = FighterAction.Standing;
                        fighter.ActionTick = 0;
                        UpdateGroundedAction(ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick);
                    }
                    else
                    {
                        fighter.ActionTick++;
                        fighter.VelX = 0;
                        fighter.VelY = 0;
                    }
                    return;

                case FighterAction.Standing:
                case FighterAction.Crouching:
                default:
                    UpdateGroundedAction(ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick);
                    return;
            }
        }

        private void UpdateGroundedAction(
            ref FighterState fighter,
            int playerNumber,
            FrameInput input,
            InputHistory history,
            MoveSet moveSet,
            int currentTick,
            int eventTick)
        {
            int vertical = input.VerticalDirection;

            if (vertical < 0)
            {
                if (fighter.Action != FighterAction.Crouching)
                {
                    fighter.Action = FighterAction.Crouching;
                    fighter.ActionTick = 1;
                }
                else
                {
                    fighter.ActionTick++;
                }

                fighter.VelX = 0;
                fighter.VelY = 0;
                return;
            }

            if (fighter.Action == FighterAction.Standing &&
                AttackSystem.TryStartAttack(ref fighter, playerNumber, history, moveSet, currentTick, eventTick, _events))
            {
                return;
            }

            if (vertical > 0)
            {
                fighter.Action = FighterAction.JumpSquat;
                fighter.ActionTick = 1;
                fighter.VelX = 0;
                fighter.VelY = 0;
                fighter.PendingJumpVelX = ComputeJumpHorizontalVelocity(input, fighter.FacingRight);
                return;
            }

            if (fighter.Action != FighterAction.Standing)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 1;
            }
            else
            {
                fighter.ActionTick++;
            }

            fighter.VelX = ComputeWalkVelocity(input, fighter.FacingRight);
            fighter.VelY = 0;
        }

        private void IntegrateMovement(ref FighterState fighter, int playerNumber, int eventTick)
        {
            if (fighter.Action == FighterAction.Airborne || fighter.Action == FighterAction.AirHitstun)
            {
                fighter.Y += fighter.VelY;
                fighter.VelY -= MoveConfig.Gravity;
                fighter.X += fighter.VelX;

                if (fighter.Y <= 0)
                {
                    fighter.Y = 0;
                    fighter.VelX = 0;
                    fighter.VelY = 0;
                    fighter.Action = FighterAction.Landing;
                    fighter.ActionTick = 0;

                    _events.Add(new CombatEvent(
                        CombatEventType.Landed,
                        playerNumber,
                        0,
                        AttackStrength.None,
                        ClampToStage(fighter.X),
                        0,
                        eventTick));
                }

                return;
            }

            fighter.X += fighter.VelX;
        }

        private static bool CanUpdateFacing(FighterAction action)
        {
            return action == FighterAction.Standing ||
                   action == FighterAction.Crouching ||
                   action == FighterAction.JumpSquat ||
                   action == FighterAction.Landing;
        }

        private static int ComputeWalkVelocity(FrameInput input, bool facingRight)
        {
            int dir = input.HorizontalDirection;
            if (dir == 0)
            {
                return 0;
            }

            int forwardDir = facingRight ? 1 : -1;
            int speed = dir == forwardDir
                ? MoveConfig.WalkForwardSpeed
                : MoveConfig.WalkBackwardSpeed;

            return dir * speed;
        }

        private static int ComputeJumpHorizontalVelocity(FrameInput input, bool facingRight)
        {
            int dir = input.HorizontalDirection;
            if (dir == 0)
            {
                return 0;
            }

            int forwardDir = facingRight ? 1 : -1;
            int speed = dir == forwardDir
                ? MoveConfig.JumpForwardSpeed
                : MoveConfig.JumpBackSpeed;

            return dir * speed;
        }

        private static void ApplyMaxDistanceConstraint(ref int p1X, ref int p2X, int v1, int v2)
        {
            int diff = p2X - p1X;
            int dist = Math.Abs(diff);
            if (dist <= MoveConfig.MaxFighterDistance)
            {
                return;
            }

            int excess = dist - MoveConfig.MaxFighterDistance;
            int pullP1Dir = diff >= 0 ? 1 : -1;
            int pullP2Dir = -pullP1Dir;

            bool p1Retreating = v1 * pullP1Dir < 0;
            bool p2Retreating = v2 * pullP2Dir < 0;

            if (p1Retreating && !p2Retreating)
            {
                p1X += pullP1Dir * excess;
            }
            else if (!p1Retreating && p2Retreating)
            {
                p2X += pullP2Dir * excess;
            }
            else
            {
                int half = excess / 2;
                int p1Pull = half + (excess % 2);
                int p2Pull = half;

                p1X += pullP1Dir * p1Pull;
                p2X += pullP2Dir * p2Pull;
            }
        }

        private static void ResolvePushboxOverlap(ref int p1X, ref int p2X, bool p1FacingRight)
        {
            p1X = ClampToStage(p1X);
            p2X = ClampToStage(p2X);

            int diff = p2X - p1X;
            int dist = Math.Abs(diff);
            if (dist >= MoveConfig.PushboxWidth)
            {
                return;
            }

            int overlap = MoveConfig.PushboxWidth - dist;
            int pushP1Dir;
            if (p1X < p2X)
            {
                pushP1Dir = -1;
            }
            else if (p1X > p2X)
            {
                pushP1Dir = 1;
            }
            else
            {
                pushP1Dir = p1FacingRight ? -1 : 1;
            }

            int pushP2Dir = -pushP1Dir;

            int half = overlap / 2;
            int p1Push = half + (overlap % 2);
            int p2Push = half;

            p1X += pushP1Dir * p1Push;
            p2X += pushP2Dir * p2Push;

            if (p1X < MoveConfig.StageMinX)
            {
                int overflow = MoveConfig.StageMinX - p1X;
                p1X = MoveConfig.StageMinX;
                p2X += overflow;
            }
            else if (p1X > MoveConfig.StageMaxX)
            {
                int overflow = p1X - MoveConfig.StageMaxX;
                p1X = MoveConfig.StageMaxX;
                p2X -= overflow;
            }

            if (p2X < MoveConfig.StageMinX)
            {
                int overflow = MoveConfig.StageMinX - p2X;
                p2X = MoveConfig.StageMinX;
                p1X += overflow;
            }
            else if (p2X > MoveConfig.StageMaxX)
            {
                int overflow = p2X - MoveConfig.StageMaxX;
                p2X = MoveConfig.StageMaxX;
                p1X -= overflow;
            }
        }

        private static int ClampToStage(int x)
        {
            if (x < MoveConfig.StageMinX)
            {
                return MoveConfig.StageMinX;
            }

            if (x > MoveConfig.StageMaxX)
            {
                return MoveConfig.StageMaxX;
            }

            return x;
        }
    }
}
