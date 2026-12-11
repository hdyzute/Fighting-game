using System;

namespace GamePK.Combat
{
    public sealed class Match
    {
        private readonly MoveSet _p1Moves;
        private readonly MoveSet _p2Moves;

        public MatchState State { get; }

        public Match() : this(MoveSet.Empty, MoveSet.Empty)
        {
        }

        public Match(MoveSet p1Moves, MoveSet p2Moves)
        {
            _p1Moves = p1Moves ?? MoveSet.Empty;
            _p2Moves = p2Moves ?? MoveSet.Empty;
            State = new MatchState();
        }

        public void Tick(FrameInput p1Input, FrameInput p2Input)
        {
            // 1. Ghi lịch sử phím.
            State.P1InputHistory.Record(p1Input);
            State.P2InputHistory.Record(p2Input);

            // 2. Đang hitstop: giảm bộ đếm, tăng Tick, dừng.
            if (State.HitstopTicks > 0)
            {
                State.HitstopTicks--;
                State.Tick++;
                return;
            }

            // 3. Trận đã kết thúc: tăng Tick, dừng.
            if (State.IsOver)
            {
                State.Tick++;
                return;
            }

            int currentTick = State.Tick;
            FighterState p1 = State.P1;
            FighterState p2 = State.P2;
            p1.WasHitInCurrentHitstop = false;
            p2.WasHitInCurrentHitstop = false;

            // 4. Cập nhật Action (đòn đánh, hitstun, di chuyển giai đoạn 1).
            UpdateActionAndVelocity(ref p1, p1Input, State.P1InputHistory, _p1Moves, currentTick);
            UpdateActionAndVelocity(ref p2, p2Input, State.P2InputHistory, _p2Moves, currentTick);

            int p1PushbackDelta = AttackSystem.ConsumePushbackDelta(ref p1);
            int p2PushbackDelta = AttackSystem.ConsumePushbackDelta(ref p2);

            int p1MoveX = p1.VelX + p1PushbackDelta;
            int p2MoveX = p2.VelX + p2PushbackDelta;

            // 5. Di chuyển (vận tốc, đẩy lùi).
            IntegrateMovement(ref p1);
            IntegrateMovement(ref p2);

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

            // 7. Dò trúng và áp kết quả.
            int hitstop = HitResolver.ResolveHits(ref p1, ref p2);
            if (hitstop > 0)
            {
                State.HitstopTicks = hitstop;
            }

            // 8. Kiểm tra K.O.
            HitResolver.CheckKO(State, p1, p2);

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

            // 10. Tăng Tick.
            State.Tick++;
        }

        private static void UpdateActionAndVelocity(
            ref FighterState fighter,
            FrameInput input,
            InputHistory history,
            MoveSet moveSet,
            int currentTick)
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
                        UpdateGroundedAction(ref fighter, input, history, moveSet, currentTick);
                    }
                    return;

                case FighterAction.Hitstun:
                    if (!AttackSystem.AdvanceHitstun(ref fighter))
                    {
                        UpdateGroundedAction(ref fighter, input, history, moveSet, currentTick);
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
                        UpdateGroundedAction(ref fighter, input, history, moveSet, currentTick);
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
                    UpdateGroundedAction(ref fighter, input, history, moveSet, currentTick);
                    return;
            }
        }

        private static void UpdateGroundedAction(
            ref FighterState fighter,
            FrameInput input,
            InputHistory history,
            MoveSet moveSet,
            int currentTick)
        {
            int vertical = input.VerticalDirection;

            // Đang ngồi hoặc giữ Xuống: không ra đòn đứng.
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

            // Chỉ ra đòn khi đang Standing (giữ Lên + bấm đòn cùng tick thì ra đòn, không nhảy).
            if (fighter.Action == FighterAction.Standing &&
                AttackSystem.TryStartAttack(ref fighter, history, moveSet, currentTick))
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

        private static void IntegrateMovement(ref FighterState fighter)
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
