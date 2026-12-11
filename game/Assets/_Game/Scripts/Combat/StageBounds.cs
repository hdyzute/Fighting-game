using System;

namespace GamePK.Combat
{
    internal static class StageBounds
    {
        internal static void ApplyMaxDistanceConstraint(ref int p1X, ref int p2X, int v1, int v2)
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

        internal static void ResolvePushboxOverlap(ref int p1X, ref int p2X, bool p1FacingRight)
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

        internal static int ClampToStage(int x)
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

        internal static bool CanUpdateFacing(FighterAction action)
        {
            return action == FighterAction.Standing ||
                   action == FighterAction.Crouching ||
                   action == FighterAction.JumpSquat ||
                   action == FighterAction.Landing;
        }

        internal static int ComputeWalkVelocity(FrameInput input, bool facingRight)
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

        internal static int ComputeJumpHorizontalVelocity(FrameInput input, bool facingRight)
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
    }
}
