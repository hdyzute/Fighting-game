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
            FighterState p1 = State.P1;
            FighterState p2 = State.P2;

            // 1. Đọc input, tính vận tốc từng người (tiến hay lùi tùy hướng quay mặt).
            int v1 = ComputeHorizontalVelocity(p1Input, p1.FacingRight);
            int v2 = ComputeHorizontalVelocity(p2Input, p2.FacingRight);

            // 2. Cộng vận tốc vào X của cả hai.
            int p1X = p1.X + v1;
            int p2X = p2.X + v2;

            // 3. Chặn khoảng cách tối đa.
            ApplyMaxDistanceConstraint(ref p1X, ref p2X, v1, v2);

            // 4. Đẩy nhau khi hai pushbox chồng lên nhau.
            ResolvePushboxOverlap(ref p1X, ref p2X, p1.FacingRight);

            // 5. Chặn trong giới hạn sàn.
            p1X = ClampToStage(p1X);
            p2X = ClampToStage(p2X);

            // 6. Quay mặt: ai đứng bên trái thì quay sang phải; bằng nhau giữ hướng cũ.
            bool p1FacingRight = p1.FacingRight;
            bool p2FacingRight = p2.FacingRight;
            if (p1X < p2X)
            {
                p1FacingRight = true;
                p2FacingRight = false;
            }
            else if (p1X > p2X)
            {
                p1FacingRight = false;
                p2FacingRight = true;
            }

            p1.X = p1X;
            p1.FacingRight = p1FacingRight;
            p2.X = p2X;
            p2.FacingRight = p2FacingRight;

            State.P1 = p1;
            State.P2 = p2;

            // 7. Tăng Tick.
            State.Tick++;
        }

        private static int ComputeHorizontalVelocity(FrameInput input, bool facingRight)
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
