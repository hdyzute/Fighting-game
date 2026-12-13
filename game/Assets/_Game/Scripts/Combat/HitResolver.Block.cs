namespace GamePK.Combat
{
    public static partial class HitResolver
    {
        public static BlockStance GetGuardStance(FighterState fighter, FrameInput input)
        {
            return GetGuardStance(fighter, input, fighter.X + (fighter.FacingRight ? 1 : -1));
        }

        public static BlockStance GetGuardStance(FighterState fighter, FrameInput input, int opponentX)
        {
            if (fighter.Action == FighterAction.Blockstun)
            {
                return fighter.IsCrouchBlocking ? BlockStance.Crouching : BlockStance.Standing;
            }

            if (fighter.Action != FighterAction.Standing && fighter.Action != FighterAction.Crouching)
            {
                return BlockStance.None;
            }

            int backDir = ComputeBackDirection(fighter, opponentX);
            if (input.HorizontalDirection != backDir)
            {
                return BlockStance.None;
            }

            return input.VerticalDirection < 0 ? BlockStance.Crouching : BlockStance.Standing;
        }

        internal static bool TryResolveBlock(
            FighterState defender,
            FrameInput defenderInput,
            int attackerX,
            HitLevel hitLevel,
            out bool isCrouchBlock)
        {
            isCrouchBlock = false;

            bool canBlock;
            if (defender.Action == FighterAction.Blockstun)
            {
                // Trong Blockstun tự động đỡ tiếp, không cần giữ lùi.
                canBlock = true;
            }
            else if (defender.Action == FighterAction.Standing || defender.Action == FighterAction.Crouching)
            {
                int backDir = ComputeBackDirection(defender, attackerX);
                canBlock = defenderInput.HorizontalDirection == backDir;
            }
            else
            {
                canBlock = false;
            }

            if (!canBlock)
            {
                return false;
            }

            isCrouchBlock = defenderInput.VerticalDirection < 0;

            if (hitLevel == HitLevel.Low)
            {
                return isCrouchBlock;
            }

            if (hitLevel == HitLevel.High)
            {
                return !isCrouchBlock;
            }

            return true;
        }

        private static int ComputeBackDirection(FighterState defender, int attackerX)
        {
            if (defender.X < attackerX)
            {
                return -1;
            }

            if (defender.X > attackerX)
            {
                return 1;
            }

            return defender.FacingRight ? -1 : 1;
        }

        internal static void ApplyBlock(ref FighterState defender, MoveData move, int awayDir, bool isCrouchBlock)
        {
            defender.Action = FighterAction.Blockstun;
            defender.ActionTick = 0;
            defender.BlockstunDuration = move.Blockstun;
            defender.IsCrouchBlocking = isCrouchBlock;
            defender.ComboCount = 0;
            defender.ComboDamage = 0;
            defender.HitstunDuration = 0;
            defender.KnockdownDuration = 0;
            defender.CurrentMove = null;
            defender.CurrentMoveStrength = AttackStrength.None;
            defender.CurrentAttackStance = AttackStance.Standing;
            defender.CurrentMoveKind = MoveKind.None;
            defender.HasHitCurrentMove = false;
            defender.LastContactTick = -1;
            defender.ChainCancelTicksRemaining = 0;
            defender.WasHitInCurrentHitstop = false;
            defender.WasBlockedInCurrentHitstop = true;
            defender.PendingJumpVelX = 0;
            defender.VelX = 0;
            defender.VelY = 0;

            SetupPushback(ref defender, move.BlockPushback, awayDir);
        }
    }
}
