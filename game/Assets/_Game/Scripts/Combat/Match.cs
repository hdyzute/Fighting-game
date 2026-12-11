using System;

namespace GamePK.Combat
{
    public sealed class Match
    {
        public MatchState State { get; }

        public Match()
        {
            State = new MatchState();
        }

        public void Tick(FrameInput p1Input, FrameInput p2Input)
        {
            State.P1InputHistory.Record(p1Input);
            State.P2InputHistory.Record(p2Input);

            FighterState p1 = State.P1;
            FighterState p2 = State.P2;

            // 1. Cập nhật Action và vận tốc theo input.
            UpdateActionAndVelocity(ref p1, p1Input);
            UpdateActionAndVelocity(ref p2, p2Input);

            // Lưu vận tốc ngang trước khi tích phân (vì chạm đất sẽ đặt VelX = 0).
            int p1MoveX = p1.VelX;
            int p2MoveX = p2.VelX;

            // 2. Di chuyển theo vận tốc.
            IntegrateMovement(ref p1);
            IntegrateMovement(ref p2);

            int p1X = p1.X;
            int p2X = p2.X;

            // 3. Chặn khoảng cách tối đa (áp dụng cả trên không).
            ApplyMaxDistanceConstraint(ref p1X, ref p2X, p1MoveX, p2MoveX);

            // 4. Đẩy nhau khi cả hai có Y < PushMaxHeight.
            if (p1.Y < MoveConfig.PushMaxHeight && p2.Y < MoveConfig.PushMaxHeight)
            {
                ResolvePushboxOverlap(ref p1X, ref p2X, p1.FacingRight);
            }

            // 5. Chặn trong giới hạn sàn (áp dụng cả trên không).
            p1X = ClampToStage(p1X);
            p2X = ClampToStage(p2X);

            p1.X = p1X;
            p2.X = p2X;

            // 6. Quay mặt: chỉ đấu sĩ không ở Airborne mới đổi hướng.
            if (p1X != p2X)
            {
                bool p1IsLeft = p1X < p2X;
                if (p1.Action != FighterAction.Airborne)
                {
                    p1.FacingRight = p1IsLeft;
                }

                if (p2.Action != FighterAction.Airborne)
                {
                    p2.FacingRight = !p1IsLeft;
                }
            }

            State.P1 = p1;
            State.P2 = p2;

            // 7. Tăng Tick.
            State.Tick++;
        }

        private static void UpdateActionAndVelocity(ref FighterState fighter, FrameInput input)
        {
            switch (fighter.Action)
            {
                case FighterAction.Airborne:
                    fighter.ActionTick++;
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
                        UpdateGroundedAction(ref fighter, input);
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
                    UpdateGroundedAction(ref fighter, input);
                    return;
            }
        }

        private static void UpdateGroundedAction(ref FighterState fighter, FrameInput input)
        {
            int vertical = input.VerticalDirection;

            if (vertical > 0)
            {
                fighter.Action = FighterAction.JumpSquat;
                fighter.ActionTick = 1;
                fighter.VelX = 0;
                fighter.VelY = 0;
                fighter.PendingJumpVelX = ComputeJumpHorizontalVelocity(input, fighter.FacingRight);
                return;
            }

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
            if (fighter.Action == FighterAction.Airborne)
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
