using System;
using System.Collections.Generic;

namespace GamePK.Combat
{
    public static partial class ThrowSystem
    {
        public static bool IsInThrowAnimation(FighterState fighter)
        {
            return fighter.Action == FighterAction.Throwing || fighter.Action == FighterAction.Thrown;
        }

        internal static bool TryStartThrow(
            ref FighterState fighter,
            InputHistory history,
            int currentTick)
        {
            if (history == null)
            {
                return false;
            }

            int lightPress = history.FindLatestPressTick(InputButtons.Light, MoveConfig.InputBufferTicks, currentTick);
            int medPress = history.FindLatestPressTick(InputButtons.Medium, MoveConfig.InputBufferTicks, currentTick);

            if (lightPress <= fighter.LastConsumedAttackTick || medPress <= fighter.LastConsumedAttackTick)
            {
                return false;
            }

            if (Math.Abs(lightPress - medPress) > 1)
            {
                return false;
            }

            StartThrowAttempt(ref fighter, Math.Max(lightPress, medPress));
            return true;
        }

        internal static bool TryPlinkReplaceWithThrow(
            ref FighterState fighter,
            InputHistory history,
            int currentTick)
        {
            // Nới 1 tick: tick trước đã ra Nhẹ hoặc Vừa trên đất (không phải từ chain cancel) và mới ở tick đầu tiên.
            if (history == null ||
                fighter.Action != FighterAction.Attacking ||
                fighter.CurrentMoveKind != MoveKind.Normal ||
                fighter.ActionTick != 1 ||
                fighter.CurrentAttackStance == AttackStance.Airborne ||
                fighter.HasHitCurrentMove ||
                fighter.StartedViaChainCancel ||
                fighter.LastConsumedAttackTick != currentTick - 1)
            {
                return false;
            }

            bool isLight = fighter.CurrentMoveStrength == AttackStrength.Light;
            bool isMedium = fighter.CurrentMoveStrength == AttackStrength.Medium;
            if (!isLight && !isMedium)
            {
                return false;
            }

            InputButtons secondButton = isLight ? InputButtons.Medium : InputButtons.Light;
            int secondPress = history.FindLatestPressTick(secondButton, 1, currentTick);
            if (secondPress != currentTick)
            {
                return false;
            }

            StartThrowAttempt(ref fighter, currentTick);
            return true;
        }

        internal static bool AdvanceThrowAttempt(ref FighterState fighter)
        {
            if (fighter.ActionTick >= CombatConfig.ThrowTotalWhiffTicks)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 0;
                fighter.VelX = 0;
                fighter.VelY = 0;
                return false;
            }

            fighter.ActionTick++;
            fighter.VelX = 0;
            fighter.VelY = 0;
            return true;
        }

        internal static bool AdvanceThrowRecovery(ref FighterState fighter)
        {
            if (fighter.ActionTick >= fighter.ThrowRecoveryDuration)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 0;
                fighter.ThrowRecoveryDuration = 0;
                fighter.VelX = 0;
                fighter.VelY = 0;
                return false;
            }

            fighter.ActionTick++;
            fighter.VelX = 0;
            fighter.VelY = 0;
            return true;
        }

        private static void StartThrowAttempt(ref FighterState fighter, int consumedTick)
        {
            fighter.Action = FighterAction.ThrowAttempt;
            fighter.ActionTick = 1;
            fighter.CurrentMove = null;
            fighter.CurrentMoveStrength = AttackStrength.None;
            fighter.CurrentAttackStance = AttackStance.Standing;
            fighter.CurrentMoveKind = MoveKind.None;
            fighter.HasHitCurrentMove = false;
            fighter.LastContactTick = -1;
            fighter.ChainCancelTicksRemaining = 0;
            fighter.StartedViaChainCancel = false;
            fighter.PendingJumpVelX = 0;
            fighter.VelX = 0;
            fighter.VelY = 0;
            fighter.LastConsumedAttackTick = consumedTick;
        }
    }
}
