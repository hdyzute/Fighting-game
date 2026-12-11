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
            RoundFlow.InitializeRound(State, Rules, 1, resetWins: true, eventTick: 0, events: _events);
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
                RoundFlow.TickIntro(State, Rules, currentTick, eventTick, _events);
                State.Tick++;
                return;
            }

            if (State.Phase == MatchPhase.MatchEnd)
            {
                if (!RoundFlow.TickMatchEnd(State, Rules, eventTick, _events))
                {
                    StepSimulation(default, default, allowInputAndHits: false, currentTick, eventTick);
                }

                State.Tick++;
                return;
            }

            if (State.Phase == MatchPhase.RoundEnd || State.IsRoundOver)
            {
                bool wasStillLaunching = State.P1.Action == FighterAction.KoLaunched ||
                                         State.P2.Action == FighterAction.KoLaunched;
                StepSimulation(default, default, allowInputAndHits: false, currentTick, eventTick);
                RoundFlow.AdvanceRoundEnd(State, Rules, wasStillLaunching, eventTick, _events);
                State.Tick++;
                return;
            }

            // 4..9. Giai đoạn Fighting: chạy logic chiến đấu và đồng hồ.
            StepSimulation(p1Input, p2Input, allowInputAndHits: true, currentTick, eventTick);
            RoundFlow.AdvanceFightingTimer(State, Rules, eventTick, _events);

            // 10. Tăng Tick.
            State.Tick++;
        }

        private void StepSimulation(
            FrameInput p1Input,
            FrameInput p2Input,
            bool allowInputAndHits,
            int currentTick,
            int eventTick)
        {
            FighterState p1 = State.P1;
            FighterState p2 = State.P2;
            p1.WasHitInCurrentHitstop = false;
            p2.WasHitInCurrentHitstop = false;
            p1.WasBlockedInCurrentHitstop = false;
            p2.WasBlockedInCurrentHitstop = false;

            int p1StartX = p1.X;
            int p2StartX = p2.X;
            InputHistory p1History = allowInputAndHits ? State.P1InputHistory : null;
            InputHistory p2History = allowInputAndHits ? State.P2InputHistory : null;

            // Đang trong hoạt cảnh ném (Throwing/Thrown): không đẩy nhau, không xét đòn thường.
            if (ThrowSystem.AdvanceThrowPair(State, ref p1, ref p2, allowInputAndHits, currentTick, eventTick, _events))
            {
                State.P1 = p1;
                State.P2 = p2;
                return;
            }

            // 4. Cập nhật Action (đòn đánh, ném, hitstun, blockstun, ngã, di chuyển).
            UpdateActionAndVelocity(ref p1, 1, p2StartX, p1Input, p1History, _p1Moves, currentTick, eventTick);
            UpdateActionAndVelocity(ref p2, 2, p1StartX, p2Input, p2History, _p2Moves, currentTick, eventTick);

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
            StageBounds.ApplyMaxDistanceConstraint(ref p1X, ref p2X, p1MoveX, p2MoveX);

            if (p1.Y < MoveConfig.PushMaxHeight && p2.Y < MoveConfig.PushMaxHeight)
            {
                StageBounds.ResolvePushboxOverlap(ref p1X, ref p2X, p1.FacingRight);
            }

            p1X = StageBounds.ClampToStage(p1X);
            p2X = StageBounds.ClampToStage(p2X);

            p1.X = p1X;
            p2.X = p2X;

            // 7 & 8. Dò trúng/đỡ (đòn đánh thắng ném nếu cùng tick), rồi xét ném.
            if (allowInputAndHits)
            {
                HitResolver.ResolveHitsAndKO(State, ref p1, ref p2, p1Input, p2Input, eventTick, _events);
                ThrowSystem.ResolveThrows(State, ref p1, ref p2, p1Input, p2Input, currentTick, eventTick, _events);
            }

            // 9. Quay mặt: chỉ khi Standing, Crouching, JumpSquat, Landing.
            if (p1X != p2X)
            {
                bool p1IsLeft = p1X < p2X;
                if (StageBounds.CanUpdateFacing(p1.Action))
                {
                    p1.FacingRight = p1IsLeft;
                }

                if (StageBounds.CanUpdateFacing(p2.Action))
                {
                    p2.FacingRight = !p1IsLeft;
                }
            }

            State.P1 = p1;
            State.P2 = p2;
        }

        private void UpdateActionAndVelocity(
            ref FighterState fighter,
            int playerNumber,
            int opponentX,
            FrameInput input,
            InputHistory history,
            MoveSet moveSet,
            int currentTick,
            int eventTick)
        {
            if (fighter.Action == FighterAction.KoLaunched)
            {
                RoundFlow.AdvanceKoPostMatch(ref fighter, playerNumber, eventTick, _events);
                return;
            }

            switch (fighter.Action)
            {
                case FighterAction.Airborne:
                    AttackSystem.AdvanceAirborne(ref fighter, playerNumber, history, moveSet, currentTick, eventTick, _events);
                    return;

                case FighterAction.AirHitstun:
                    fighter.ActionTick++;
                    return;

                case FighterAction.Attacking:
                    if (ThrowSystem.TryPlinkReplaceWithThrow(ref fighter, history, currentTick)) return;
                    if (AttackSystem.TryChainCancel(ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick, _events)) return;
                    if (!AttackSystem.AdvanceAttack(ref fighter))
                        UpdateGroundedAction(ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick);
                    return;

                case FighterAction.ThrowAttempt:
                    if (!ThrowSystem.AdvanceThrowAttempt(ref fighter))
                        UpdateGroundedAction(ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick);
                    return;

                case FighterAction.ThrowRecovering:
                    if (!ThrowSystem.AdvanceThrowRecovery(ref fighter))
                        UpdateGroundedAction(ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick);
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

                case FighterAction.KnockedDown:
                    if (!AttackSystem.AdvanceKnockdown(ref fighter))
                    {
                        if (fighter.X != opponentX)
                        {
                            fighter.FacingRight = fighter.X < opponentX;
                        }

                        UpdateGroundedAction(ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick);
                    }
                    return;

                case FighterAction.JumpSquat:
                    if (fighter.ActionTick >= MoveConfig.JumpSquatTicks)
                    {
                        fighter.Action = FighterAction.Airborne;
                        fighter.ActionTick = 1;
                        fighter.HasUsedAirAttack = false;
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
            bool holdingDown = vertical < 0;

            if (ThrowSystem.TryStartThrow(ref fighter, history, currentTick))
            {
                return;
            }

            if (AttackSystem.TryStartGroundAttack(ref fighter, playerNumber, history, moveSet, holdingDown, currentTick, eventTick, _events))
            {
                return;
            }

            if (holdingDown)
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

            if (vertical > 0)
            {
                fighter.Action = FighterAction.JumpSquat;
                fighter.ActionTick = 1;
                fighter.VelX = 0;
                fighter.VelY = 0;
                fighter.PendingJumpVelX = StageBounds.ComputeJumpHorizontalVelocity(input, fighter.FacingRight);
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

            fighter.VelX = StageBounds.ComputeWalkVelocity(input, fighter.FacingRight);
            fighter.VelY = 0;
        }

        private void IntegrateMovement(ref FighterState fighter, int playerNumber, int eventTick)
        {
            if (fighter.Action == FighterAction.KoLaunched ||
                (fighter.Action == FighterAction.KnockedDown && fighter.Health <= 0))
            {
                return;
            }

            if (AttackSystem.IsAirborneState(fighter))
            {
                fighter.Y += fighter.VelY;
                fighter.VelY -= MoveConfig.Gravity;
                fighter.X += fighter.VelX;

                if (fighter.Y <= 0)
                {
                    fighter.Y = 0;
                    fighter.VelX = 0;
                    fighter.VelY = 0;
                    AttackSystem.CancelAirAttackOnLanding(ref fighter);
                    fighter.Action = FighterAction.Landing;
                    fighter.ActionTick = 0;

                    _events.Add(new CombatEvent(
                        CombatEventType.Landed,
                        playerNumber,
                        0,
                        AttackStrength.None,
                        StageBounds.ClampToStage(fighter.X),
                        0,
                        eventTick));
                }

                return;
            }

            fighter.X += fighter.VelX;
        }
    }
}
