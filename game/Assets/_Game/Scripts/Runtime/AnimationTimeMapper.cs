using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public static class AnimationTimeMapper
    {
        public static float MapAttackTime(
            int tick,
            int activeStartTick,
            int totalTicks,
            float startTime,
            float impactTime,
            float endTime)
        {
            float start = Mathf.Max(0f, startTime);
            float end = Mathf.Max(start, endTime);
            float impact = Mathf.Clamp(impactTime, start, end);

            if (totalTicks <= 1 || tick <= 1)
            {
                return start;
            }

            if (tick >= totalTicks)
            {
                return end;
            }

            int clampedActive = Mathf.Clamp(activeStartTick, 1, totalTicks);
            if (tick <= clampedActive)
            {
                if (clampedActive <= 1)
                {
                    return impact;
                }

                float t = (float)(tick - 1) / (clampedActive - 1);
                return start + (impact - start) * t;
            }

            int recoverySpan = totalTicks - clampedActive;
            if (recoverySpan <= 0)
            {
                return end;
            }

            float recoveryT = (float)(tick - clampedActive) / recoverySpan;
            return impact + (end - impact) * recoveryT;
        }

        public static float MapAttackTime(MoveData move, int tick, AnimationBinding binding)
        {
            if (move == null || binding == null)
            {
                return 0f;
            }

            return MapAttackTime(
                tick,
                move.ActiveStartTick,
                move.TotalTicks,
                binding.StartTime,
                binding.ImpactTime,
                binding.EffectiveEndTime);
        }

        public static float MapLoopTime(float elapsedSeconds, float startTime, float endTime)
        {
            float start = Mathf.Max(0f, startTime);
            float duration = endTime - start;
            if (duration <= 0.0001f)
            {
                return start;
            }

            float wrapped = elapsedSeconds % duration;
            if (wrapped < 0f)
            {
                wrapped += duration;
            }

            return start + wrapped;
        }

        public static float MapLinearTime(int tick, int totalTicks, float startTime, float endTime)
        {
            float start = Mathf.Max(0f, startTime);
            float end = Mathf.Max(start, endTime);

            if (totalTicks <= 1 || tick <= 1)
            {
                return start;
            }

            if (tick >= totalTicks)
            {
                return end;
            }

            float t = (float)(tick - 1) / (totalTicks - 1);
            return start + (end - start) * t;
        }

        public static float MapStateTime(
            FighterState fighter,
            AnimationSlot slot,
            AnimationBinding binding,
            int expectedHitstunTicks,
            float loopSeconds)
        {
            float start = binding.StartTime;
            float end = binding.EffectiveEndTime;

            if (fighter.Action == FighterAction.Attacking && fighter.CurrentMove != null)
            {
                return MapAttackTime(fighter.CurrentMove, fighter.ActionTick, binding);
            }

            if (slot == AnimationSlot.Victory || binding.Loop)
            {
                return MapLoopTime(loopSeconds, start, end);
            }

            switch (fighter.Action)
            {
                case FighterAction.JumpSquat:
                    return MapLinearTime(fighter.ActionTick, AnimationStateResolver.TotalJumpTicks, start, end);
                case FighterAction.Airborne:
                    return MapLinearTime(MoveConfig.JumpSquatTicks + fighter.ActionTick, AnimationStateResolver.TotalJumpTicks, start, end);
                case FighterAction.Landing:
                    return MapLinearTime(fighter.ActionTick, MoveConfig.LandingTicks, start, end);
                case FighterAction.Hitstun:
                    return MapLinearTime(fighter.ActionTick, Mathf.Max(10, expectedHitstunTicks), start, end);
                case FighterAction.AirHitstun:
                case FighterAction.KoLaunched:
                    return slot == AnimationSlot.HitHeavy
                        ? MapLinearTime(fighter.ActionTick, 14, start, end)
                        : MapLinearTime(fighter.ActionTick - 14, 28, start, end);
                case FighterAction.KnockedDown:
                    if (slot == AnimationSlot.GetUp)
                    {
                        int getUpStart = CombatConfig.KnockdownTicks - AnimationStateResolver.GetUpTicksAtEnd;
                        return MapLinearTime(fighter.ActionTick - getUpStart, AnimationStateResolver.GetUpTicksAtEnd, start, end);
                    }

                    int downSpan = fighter.Health > 0
                        ? Mathf.Max(1, CombatConfig.KnockdownTicks - AnimationStateResolver.GetUpTicksAtEnd)
                        : 36;
                    return MapLinearTime(fighter.ActionTick, downSpan, start, end);
                case FighterAction.ThrowAttempt:
                case FighterAction.Throwing:
                case FighterAction.ThrowRecovering:
                case FighterAction.Thrown:
                    return MapLinearTime(fighter.ActionTick, CombatConfig.ThrowAnimTicks, start, end);
                default:
                    return MapLoopTime(loopSeconds, start, end);
            }
        }
    }
}
