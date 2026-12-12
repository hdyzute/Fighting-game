using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    internal static class SwordSwingArc
    {
        public const float GuardAngleDeg = 22f;

        public static float ComputeSwingAngle(FighterState fighter)
        {
            if (fighter.Action != FighterAction.Attacking || fighter.CurrentMove == null)
            {
                if (fighter.Action == FighterAction.Hitstun ||
                    fighter.Action == FighterAction.AirHitstun ||
                    fighter.Action == FighterAction.KoLaunched)
                {
                    return -45f;
                }

                return GuardAngleDeg;
            }

            MoveData move = fighter.CurrentMove;
            int tick = fighter.ActionTick;
            GetSwingArc(fighter, out float windupTargetDeg, out float activeEndDeg);

            if (tick < move.ActiveStartTick)
            {
                int startupFrames = Mathf.Max(1, move.Startup - 1);
                float t = Mathf.Clamp01((float)tick / startupFrames);
                return Mathf.Lerp(GuardAngleDeg, windupTargetDeg, t);
            }

            if (tick <= move.ActiveEndTick)
            {
                float t = (float)(tick - move.ActiveStartTick + 1) / Mathf.Max(1, move.Active);
                return Mathf.Lerp(windupTargetDeg, activeEndDeg, Mathf.Clamp01(t));
            }

            int recTick = tick - move.ActiveEndTick;
            float recT = Mathf.Clamp01((float)recTick / Mathf.Max(1, move.Recovery));
            float followThroughDeg = activeEndDeg + 12f;
            if (recT < 0.25f)
            {
                return Mathf.Lerp(activeEndDeg, followThroughDeg, recT / 0.25f);
            }

            return Mathf.Lerp(followThroughDeg, GuardAngleDeg, (recT - 0.25f) / 0.75f);
        }

        public static void GetSwingArc(FighterState fighter, out float windupDeg, out float activeEndDeg)
        {
            if (fighter.CurrentMoveKind == MoveKind.SpecialAntiAir)
            {
                windupDeg = 135f;
                activeEndDeg = -18f;
                return;
            }

            if (fighter.CurrentMoveKind == MoveKind.SpecialRush)
            {
                windupDeg = -55f;
                activeEndDeg = 108f;
                return;
            }

            if (fighter.CurrentMoveKind == MoveKind.SpecialProjectile || fighter.CurrentMoveKind == MoveKind.Super)
            {
                windupDeg = -45f;
                activeEndDeg = 90f;
                return;
            }

            AttackStrength strength = fighter.CurrentMoveStrength;
            if (fighter.CurrentAttackStance == AttackStance.Crouching)
            {
                if (strength == AttackStrength.Heavy)
                {
                    windupDeg = -15f;
                    activeEndDeg = 122f;
                }
                else if (strength == AttackStrength.Medium)
                {
                    windupDeg = 35f;
                    activeEndDeg = 110f;
                }
                else
                {
                    windupDeg = 55f;
                    activeEndDeg = 102f;
                }

                return;
            }

            if (fighter.CurrentAttackStance == AttackStance.Airborne)
            {
                if (strength == AttackStrength.Medium)
                {
                    windupDeg = -115f;
                    activeEndDeg = 145f;
                }
                else if (strength == AttackStrength.Heavy)
                {
                    windupDeg = 10f;
                    activeEndDeg = 160f;
                }
                else
                {
                    windupDeg = 30f;
                    activeEndDeg = 145f;
                }

                return;
            }

            windupDeg = strength == AttackStrength.Heavy ? -72f
                : strength == AttackStrength.Medium ? -62f
                : -52f;
            activeEndDeg = windupDeg + 150f;
        }
    }
}
