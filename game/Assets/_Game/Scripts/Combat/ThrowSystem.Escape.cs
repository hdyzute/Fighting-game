using System;
using System.Collections.Generic;

namespace GamePK.Combat
{
    public static partial class ThrowSystem
    {
        private static bool HasThrowTechInput(FighterState victim, InputHistory history, int currentTick)
        {
            if (history == null)
            {
                return false;
            }

            int lightPress = history.FindLatestPressTick(InputButtons.Light, 2, currentTick);
            int medPress = history.FindLatestPressTick(InputButtons.Medium, 2, currentTick);
            if (lightPress < 0 || medPress < 0)
            {
                return false;
            }

            if (Math.Abs(lightPress - medPress) > 1)
            {
                return false;
            }

            int maxPress = Math.Max(lightPress, medPress);
            int minPress = Math.Min(lightPress, medPress);

            return maxPress == currentTick &&
                   minPress >= victim.ThrowGrabTick &&
                   maxPress > victim.LastConsumedAttackTick;
        }

        private static void ExecuteThrowTech(
            ref FighterState p1,
            ref FighterState p2,
            int techerPlayer,
            int otherPlayer,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            int p1X = p1.X;
            int p2X = p2.X;
            SeparateForTech(ref p1X, ref p2X, p1.FacingRight);
            p1.X = p1X;
            p2.X = p2X;

            if (p1X != p2X)
            {
                bool p1IsLeft = p1X < p2X;
                p1.FacingRight = p1IsLeft;
                p2.FacingRight = !p1IsLeft;
            }

            SetThrowRecovering(ref p1, CombatConfig.ThrowTechRecovery, currentTick);
            SetThrowRecovering(ref p2, CombatConfig.ThrowTechRecovery, currentTick);

            int midX = (p1.X + p2.X) / 2;
            events.Add(new CombatEvent(
                CombatEventType.ThrowTech,
                techerPlayer,
                otherPlayer,
                AttackStrength.None,
                midX,
                1000,
                eventTick));
        }

        private static void SeparateForTech(ref int p1X, ref int p2X, bool p1FacingRight)
        {
            p1X = StageBounds.ClampToStage(p1X);
            p2X = StageBounds.ClampToStage(p2X);

            int diff = p2X - p1X;
            int dist = Math.Abs(diff);
            if (dist >= CombatConfig.ThrowTechSeparation)
            {
                return;
            }

            int need = CombatConfig.ThrowTechSeparation - dist;
            int pushP1Dir = p1X < p2X ? -1 : p1X > p2X ? 1 : (p1FacingRight ? -1 : 1);
            int pushP2Dir = -pushP1Dir;

            int half = need / 2;
            int p1Push = half + (need % 2);
            int p2Push = half;

            p1X += pushP1Dir * p1Push;
            p2X += pushP2Dir * p2Push;

            if (p1X < MoveConfig.StageMinX)
            {
                int ov = MoveConfig.StageMinX - p1X;
                p1X = MoveConfig.StageMinX;
                p2X = StageBounds.ClampToStage(p2X + ov);
            }
            else if (p1X > MoveConfig.StageMaxX)
            {
                int ov = p1X - MoveConfig.StageMaxX;
                p1X = MoveConfig.StageMaxX;
                p2X = StageBounds.ClampToStage(p2X - ov);
            }

            if (p2X < MoveConfig.StageMinX)
            {
                int ov = MoveConfig.StageMinX - p2X;
                p2X = MoveConfig.StageMinX;
                p1X = StageBounds.ClampToStage(p1X + ov);
            }
            else if (p2X > MoveConfig.StageMaxX)
            {
                int ov = p2X - MoveConfig.StageMaxX;
                p2X = MoveConfig.StageMaxX;
                p1X = StageBounds.ClampToStage(p1X - ov);
            }
        }
    }
}
