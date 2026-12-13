using System;
using System.Collections.Generic;

namespace GamePK.Combat
{
    public static partial class ThrowSystem
    {
        internal static void ResolveThrows(
            MatchState state,
            ref FighterState p1,
            ref FighterState p2,
            FrameInput p1Input,
            FrameInput p2Input,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            if (state.IsRoundOver || state.HitstopTicks > 0)
            {
                return;
            }

            bool p1Active = IsThrowActive(p1);
            bool p2Active = IsThrowActive(p2);
            if (!p1Active && !p2Active)
            {
                return;
            }

            if (p1.Y != 0 || p2.Y != 0)
            {
                return;
            }

            int dist = Math.Abs(p1.X - p2.X);
            if (dist > CombatConfig.ThrowRange)
            {
                return;
            }

            // Hai người cùng ném bắt được nhau cùng tick -> tự động gỡ.
            if (p1Active && p2Active)
            {
                ExecuteThrowTech(ref p1, ref p2, techerPlayer: 0, otherPlayer: 0, currentTick, eventTick, events);
                return;
            }

            if (p1Active && CanBeThrown(p2))
            {
                StartThrowGrab(ref p1, 1, p1Input, ref p2, 2, currentTick, eventTick, events);
            }
            else if (p2Active && CanBeThrown(p1))
            {
                StartThrowGrab(ref p2, 2, p2Input, ref p1, 1, currentTick, eventTick, events);
            }
        }

        private static bool IsThrowActive(FighterState fighter)
        {
            return fighter.Action == FighterAction.ThrowAttempt &&
                   fighter.ActionTick >= CombatConfig.ThrowStartup &&
                   fighter.ActionTick <= CombatConfig.ThrowStartup + CombatConfig.ThrowActive - 1;
        }

        private static bool CanBeThrown(FighterState target)
        {
            if (target.Y != 0 || SpecialSystem.IsInvulnerable(target))
            {
                return false;
            }

            switch (target.Action)
            {
                case FighterAction.Standing:
                case FighterAction.Crouching:
                case FighterAction.JumpSquat:
                case FighterAction.Landing:
                case FighterAction.ThrowAttempt:
                    return true;
                case FighterAction.Attacking:
                    return target.CurrentAttackStance != AttackStance.Airborne;
                default:
                    return false;
            }
        }

        private static void StartThrowGrab(
            ref FighterState thrower,
            int throwerNum,
            FrameInput throwerInput,
            ref FighterState victim,
            int victimNum,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            int backDir = thrower.FacingRight ? -1 : 1;
            bool throwBackward = throwerInput.HorizontalDirection == backDir;

            int throwDir = thrower.FacingRight ? 1 : -1;
            if (throwBackward)
            {
                throwDir = -throwDir;
            }

            int targetX = StageBounds.ClampToStage(thrower.X + throwDir * CombatConfig.ThrowLandDistance);

            thrower.Action = FighterAction.Throwing;
            thrower.ActionTick = 0;
            thrower.ThrowBackward = throwBackward;
            thrower.ThrowGrabTick = currentTick;
            thrower.CurrentMove = null;
            thrower.CurrentMoveStrength = AttackStrength.None;
            thrower.CurrentMoveKind = MoveKind.None;
            thrower.HasHitCurrentMove = false;
            thrower.ChainCancelTicksRemaining = 0;
            thrower.VelX = 0;
            thrower.VelY = 0;

            victim.Action = FighterAction.Thrown;
            victim.ActionTick = 0;
            victim.ThrowBackward = throwBackward;
            victim.ThrowStartX = victim.X;
            victim.ThrowTargetX = targetX;
            victim.ThrowGrabTick = currentTick;
            victim.CurrentMove = null;
            victim.CurrentMoveStrength = AttackStrength.None;
            victim.CurrentAttackStance = AttackStance.Standing;
            victim.CurrentMoveKind = MoveKind.None;
            victim.HasHitCurrentMove = false;
            victim.ChainCancelTicksRemaining = 0;
            victim.PendingJumpVelX = 0;
            victim.IsCrouchBlocking = false;
            victim.VelX = 0;
            victim.VelY = 0;

            int midX = (thrower.X + victim.X) / 2;
            events.Add(new CombatEvent(
                CombatEventType.ThrowGrab,
                throwerNum,
                victimNum,
                AttackStrength.None,
                midX,
                900,
                eventTick));
        }
    }
}
