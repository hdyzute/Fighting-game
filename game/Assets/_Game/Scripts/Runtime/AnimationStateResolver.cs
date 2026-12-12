using System;
using GamePK.Combat;

namespace GamePK.Runtime
{
    public static class AnimationStateResolver
    {
        public const int GetUpTicksAtEnd = 30;
        public const int TotalJumpTicks = MoveConfig.JumpSquatTicks + 41;

        public static AnimationSlot ResolveSlot(
            FighterState fighter,
            AttackStrength lastHitStrength = AttackStrength.Light,
            bool isRoundWinner = false)
        {
            if (isRoundWinner &&
                (fighter.Action == FighterAction.Standing || fighter.Action == FighterAction.Crouching))
            {
                return AnimationSlot.Victory;
            }

            switch (fighter.Action)
            {
                case FighterAction.Standing:
                    if (fighter.VelX != 0)
                    {
                        bool movingForward = (fighter.FacingRight && fighter.VelX > 0) ||
                                             (!fighter.FacingRight && fighter.VelX < 0);
                        return movingForward ? AnimationSlot.WalkForward : AnimationSlot.WalkBack;
                    }

                    return AnimationSlot.Idle;

                case FighterAction.Crouching:
                    return AnimationSlot.CrouchIdle;

                case FighterAction.JumpSquat:
                case FighterAction.Airborne:
                    return AnimationSlot.Jump;

                case FighterAction.Landing:
                    return AnimationSlot.Land;

                case FighterAction.Attacking:
                    return ResolveAttackSlot(
                        fighter.CurrentMoveKind,
                        fighter.CurrentAttackStance,
                        fighter.CurrentMoveStrength);

                case FighterAction.Blockstun:
                    return fighter.IsCrouchBlocking ? AnimationSlot.CrouchBlock : AnimationSlot.Block;

                case FighterAction.Hitstun:
                    return lastHitStrength == AttackStrength.Heavy
                        ? AnimationSlot.HitHeavy
                        : AnimationSlot.HitLight;

                case FighterAction.AirHitstun:
                case FighterAction.KoLaunched:
                    return fighter.ActionTick <= 14 ? AnimationSlot.HitHeavy : AnimationSlot.KnockDown;

                case FighterAction.KnockedDown:
                    if (fighter.Health > 0 && fighter.ActionTick > CombatConfig.KnockdownTicks - GetUpTicksAtEnd)
                    {
                        return AnimationSlot.GetUp;
                    }

                    return AnimationSlot.KnockDown;

                case FighterAction.ThrowAttempt:
                case FighterAction.Throwing:
                case FighterAction.ThrowRecovering:
                    return AnimationSlot.Throw;

                case FighterAction.Thrown:
                    return AnimationSlot.Thrown;

                default:
                    return AnimationSlot.Idle;
            }
        }

        public static AnimationSlot ResolveAttackSlot(
            MoveKind kind,
            AttackStance stance,
            AttackStrength strength)
        {
            switch (kind)
            {
                case MoveKind.SpecialProjectile:
                    return AnimationSlot.Projectile;
                case MoveKind.SpecialRush:
                    return AnimationSlot.Rush;
                case MoveKind.SpecialAntiAir:
                    return AnimationSlot.AntiAir;
                case MoveKind.Super:
                    return AnimationSlot.Super;
            }

            if (stance == AttackStance.Crouching)
            {
                if (strength == AttackStrength.Heavy) return AnimationSlot.CrouchHeavy;
                if (strength == AttackStrength.Medium) return AnimationSlot.CrouchMedium;
                return AnimationSlot.CrouchLight;
            }

            if (stance == AttackStance.Airborne)
            {
                if (strength == AttackStrength.Heavy) return AnimationSlot.AirHeavy;
                if (strength == AttackStrength.Medium) return AnimationSlot.AirMedium;
                return AnimationSlot.AirLight;
            }

            if (strength == AttackStrength.Heavy) return AnimationSlot.AttackHeavy;
            if (strength == AttackStrength.Medium) return AnimationSlot.AttackMedium;
            return AnimationSlot.AttackLight;
        }

        public static AnimationBinding ResolveBindingWithFallback(
            AnimationSlot slot,
            Func<AnimationSlot, AnimationBinding> lookup)
        {
            if (lookup == null)
            {
                return null;
            }

            AnimationSlot[] chain = GetFallbackChain(slot);
            for (int i = 0; i < chain.Length; i++)
            {
                AnimationBinding candidate = lookup(chain[i]);
                if (candidate != null && candidate.Clip != null)
                {
                    return candidate;
                }
            }

            return null;
        }

        public static AnimationSlot[] GetFallbackChain(AnimationSlot slot)
        {
            switch (slot)
            {
                case AnimationSlot.CrouchLight:
                    return new[] { AnimationSlot.CrouchLight, AnimationSlot.AttackLight, AnimationSlot.AttackMedium };
                case AnimationSlot.CrouchMedium:
                    return new[] { AnimationSlot.CrouchMedium, AnimationSlot.AttackMedium };
                case AnimationSlot.CrouchHeavy:
                    return new[] { AnimationSlot.CrouchHeavy, AnimationSlot.AttackHeavy, AnimationSlot.AttackMedium };
                case AnimationSlot.AirLight:
                    return new[] { AnimationSlot.AirLight, AnimationSlot.AirMedium, AnimationSlot.AttackMedium };
                case AnimationSlot.AirMedium:
                    return new[] { AnimationSlot.AirMedium, AnimationSlot.AttackMedium };
                case AnimationSlot.AirHeavy:
                    return new[] { AnimationSlot.AirHeavy, AnimationSlot.AirMedium, AnimationSlot.AttackMedium };
                case AnimationSlot.CrouchBlock:
                    return new[] { AnimationSlot.CrouchBlock, AnimationSlot.Block, AnimationSlot.Idle, AnimationSlot.AttackMedium };
                case AnimationSlot.AntiAir:
                    return new[] { AnimationSlot.AntiAir, AnimationSlot.AttackHeavy, AnimationSlot.AttackMedium };
                case AnimationSlot.Super:
                    return new[] { AnimationSlot.Super, AnimationSlot.Projectile, AnimationSlot.AttackMedium };
                case AnimationSlot.Throw:
                    return new[] { AnimationSlot.Throw, AnimationSlot.AttackMedium };
                case AnimationSlot.Thrown:
                    return new[] { AnimationSlot.Thrown, AnimationSlot.HitHeavy, AnimationSlot.HitLight, AnimationSlot.AttackMedium };
                case AnimationSlot.HitHeavy:
                case AnimationSlot.KnockDown:
                case AnimationSlot.GetUp:
                    return new[] { slot, AnimationSlot.HitLight, AnimationSlot.AttackMedium };
                case AnimationSlot.HitLight:
                    return new[] { AnimationSlot.HitLight, AnimationSlot.HitHeavy, AnimationSlot.AttackMedium };
                case AnimationSlot.AttackLight:
                case AnimationSlot.AttackHeavy:
                case AnimationSlot.Projectile:
                case AnimationSlot.Rush:
                    return new[] { slot, AnimationSlot.AttackMedium };
                case AnimationSlot.AttackMedium:
                    return new[] { AnimationSlot.AttackMedium };
                default:
                    return new[] { slot, AnimationSlot.Idle, AnimationSlot.AttackMedium };
            }
        }

        public static bool ShouldBlendTransition(FighterAction fromAction, FighterAction toAction)
        {
            if (toAction == FighterAction.Attacking ||
                toAction == FighterAction.Hitstun ||
                toAction == FighterAction.AirHitstun ||
                toAction == FighterAction.Blockstun ||
                toAction == FighterAction.KoLaunched ||
                toAction == FighterAction.Thrown ||
                toAction == FighterAction.ThrowAttempt ||
                toAction == FighterAction.Throwing)
            {
                return false;
            }

            return true;
        }
    }
}
