namespace GamePK.Combat
{
    public static partial class AttackSystem
    {
        internal static bool AdvanceAttack(ref FighterState fighter)
        {
            if (fighter.CurrentAttackStance == AttackStance.Airborne)
            {
                if (fighter.CurrentMove == null || fighter.ActionTick >= fighter.CurrentMove.TotalTicks)
                {
                    fighter.Action = FighterAction.Airborne;
                    fighter.ActionTick = 1;
                    fighter.CurrentMove = null;
                    fighter.CurrentMoveStrength = AttackStrength.None;
                    fighter.CurrentAttackStance = AttackStance.Standing;
                    fighter.HasHitCurrentMove = false;
                    return true;
                }

                fighter.ActionTick++;
                return true;
            }

            if (fighter.CurrentMove == null || fighter.ActionTick >= fighter.CurrentMove.TotalTicks)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 0;
                fighter.CurrentMove = null;
                fighter.CurrentMoveStrength = AttackStrength.None;
                fighter.CurrentAttackStance = AttackStance.Standing;
                fighter.CurrentMoveKind = MoveKind.None;
                fighter.HasHitCurrentMove = false;
                fighter.LastContactTick = -1;
                fighter.ChainCancelTicksRemaining = 0;
                fighter.VelX = 0;
                fighter.VelY = 0;
                return false;
            }

            fighter.ActionTick++;
            fighter.VelX = SpecialSystem.ComputeMoveVelX(fighter);
            fighter.VelY = 0;
            return true;
        }

        internal static bool AdvanceHitstun(ref FighterState fighter)
        {
            if (fighter.ActionTick >= fighter.HitstunDuration)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 0;
                fighter.HitstunDuration = 0;
                ClearPushback(ref fighter);
                fighter.VelX = 0;
                fighter.VelY = 0;
                return false;
            }

            fighter.ActionTick++;
            fighter.VelX = 0;
            fighter.VelY = 0;
            return true;
        }

        internal static bool AdvanceBlockstun(ref FighterState fighter, FrameInput input)
        {
            if (fighter.ActionTick >= fighter.BlockstunDuration)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 0;
                fighter.BlockstunDuration = 0;
                fighter.IsCrouchBlocking = false;
                ClearPushback(ref fighter);
                fighter.VelX = 0;
                fighter.VelY = 0;
                return false;
            }

            fighter.ActionTick++;
            fighter.IsCrouchBlocking = input.VerticalDirection < 0;
            fighter.VelX = 0;
            fighter.VelY = 0;
            return true;
        }

        internal static bool AdvanceKnockdown(ref FighterState fighter)
        {
            // K.O. nằm luôn, không đứng dậy.
            if (fighter.Health <= 0 || fighter.KnockdownDuration <= 0)
            {
                fighter.VelX = 0;
                fighter.VelY = 0;
                return true;
            }

            if (fighter.ActionTick >= fighter.KnockdownDuration)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 0;
                fighter.KnockdownDuration = 0;
                ClearPushback(ref fighter);
                fighter.VelX = 0;
                fighter.VelY = 0;
                return false;
            }

            fighter.ActionTick++;
            fighter.VelX = 0;
            fighter.VelY = 0;
            return true;
        }

        internal static void CancelAirAttackOnLanding(ref FighterState fighter)
        {
            fighter.CurrentMove = null;
            fighter.CurrentMoveStrength = AttackStrength.None;
            fighter.CurrentAttackStance = AttackStance.Standing;
            fighter.CurrentMoveKind = MoveKind.None;
            fighter.HasHitCurrentMove = false;
            fighter.HasUsedAirAttack = false;
        }

        internal static int ConsumePushbackDelta(ref FighterState fighter)
        {
            bool inPushbackState = fighter.Action == FighterAction.Hitstun ||
                                   fighter.Action == FighterAction.Blockstun ||
                                   fighter.Action == FighterAction.KnockedDown;
            if (!inPushbackState || fighter.PushbackTicksRemaining <= 0)
            {
                return 0;
            }

            int amount = fighter.PushbackPerTick + fighter.PushbackFirstTickExtra;
            fighter.PushbackFirstTickExtra = 0;
            fighter.PushbackTicksRemaining--;
            return fighter.PushbackDir * amount;
        }

        internal static void ApplyPushbackWithCornerTransfer(
            ref int p1X,
            ref int p2X,
            int p1Delta,
            int p2Delta)
        {
            int p1Unapplied = 0;
            if (p1Delta != 0)
            {
                int target = p1X + p1Delta;
                int clamped = StageBounds.ClampToStage(target);
                p1Unapplied = target - clamped;
                p1X = clamped;
            }

            int p2Unapplied = 0;
            if (p2Delta != 0)
            {
                int target = p2X + p2Delta;
                int clamped = StageBounds.ClampToStage(target);
                p2Unapplied = target - clamped;
                p2X = clamped;
            }

            if (p2Unapplied != 0)
            {
                p1X -= p2Unapplied;
            }

            if (p1Unapplied != 0)
            {
                p2X -= p1Unapplied;
            }
        }

        private static void ClearPushback(ref FighterState fighter)
        {
            fighter.PushbackTicksRemaining = 0;
            fighter.PushbackPerTick = 0;
            fighter.PushbackFirstTickExtra = 0;
            fighter.PushbackDir = 0;
        }
    }
}
