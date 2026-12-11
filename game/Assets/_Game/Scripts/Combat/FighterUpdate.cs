using System.Collections.Generic;

namespace GamePK.Combat
{
    internal static class FighterUpdate
    {
        internal static void UpdateActionAndVelocity(
            MatchState state,
            ref FighterState fighter,
            int playerNumber,
            int opponentX,
            FrameInput input,
            InputHistory history,
            MoveSet moveSet,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            if (fighter.Action == FighterAction.KoLaunched)
            {
                RoundFlow.AdvanceKoPostMatch(ref fighter, playerNumber, eventTick, events);
                return;
            }

            switch (fighter.Action)
            {
                case FighterAction.Airborne:
                    AttackSystem.AdvanceAirborne(ref fighter, playerNumber, history, moveSet, currentTick, eventTick, events);
                    return;

                case FighterAction.AirHitstun:
                    fighter.ActionTick++;
                    return;

                case FighterAction.Attacking:
                    if (ThrowSystem.TryPlinkReplaceWithThrow(ref fighter, history, currentTick)) return;
                    if (SpecialSystem.TryCancel(state, ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick, events)) return;
                    if (AttackSystem.TryChainCancel(ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick, events)) return;
                    if (!AttackSystem.AdvanceAttack(ref fighter))
                        UpdateGroundedAction(state, ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick, events);
                    return;

                case FighterAction.ThrowAttempt:
                    if (!ThrowSystem.AdvanceThrowAttempt(ref fighter))
                        UpdateGroundedAction(state, ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick, events);
                    return;

                case FighterAction.ThrowRecovering:
                    if (!ThrowSystem.AdvanceThrowRecovery(ref fighter))
                        UpdateGroundedAction(state, ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick, events);
                    return;

                case FighterAction.Hitstun:
                    if (!AttackSystem.AdvanceHitstun(ref fighter))
                    {
                        UpdateGroundedAction(state, ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick, events);
                    }
                    return;

                case FighterAction.Blockstun:
                    if (!AttackSystem.AdvanceBlockstun(ref fighter, input))
                    {
                        UpdateGroundedAction(state, ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick, events);
                    }
                    return;

                case FighterAction.KnockedDown:
                    if (!AttackSystem.AdvanceKnockdown(ref fighter))
                    {
                        if (fighter.X != opponentX)
                        {
                            fighter.FacingRight = fighter.X < opponentX;
                        }

                        UpdateGroundedAction(state, ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick, events);
                    }
                    return;

                case FighterAction.JumpSquat:
                    if (fighter.ActionTick >= MoveConfig.JumpSquatTicks)
                    {
                        fighter.Action = FighterAction.Airborne;
                        fighter.ActionTick = 1;
                        fighter.HasUsedAirAttack = false;
                        fighter.VelX = fighter.PendingJumpVelX;
                        fighter.VelY = MoveConfig.JumpVelocity;
                        fighter.PendingJumpVelX = 0;

                        events.Add(new CombatEvent(
                            CombatEventType.JumpStarted,
                            playerNumber,
                            0,
                            AttackStrength.None,
                            fighter.X,
                            fighter.Y,
                            eventTick));
                    }
                    else
                    {
                        fighter.ActionTick++;
                        fighter.VelX = 0;
                        fighter.VelY = 0;
                    }
                    return;

                case FighterAction.Landing:
                    if (fighter.ActionTick >= MoveConfig.LandingTicks)
                    {
                        fighter.Action = FighterAction.Standing;
                        fighter.ActionTick = 0;
                        UpdateGroundedAction(state, ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick, events);
                    }
                    else
                    {
                        fighter.ActionTick++;
                        fighter.VelX = 0;
                        fighter.VelY = 0;
                    }
                    return;

                case FighterAction.Standing:
                case FighterAction.Crouching:
                default:
                    UpdateGroundedAction(state, ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick, events);
                    return;
            }
        }

        internal static void UpdateGroundedAction(
            MatchState state,
            ref FighterState fighter,
            int playerNumber,
            FrameInput input,
            InputHistory history,
            MoveSet moveSet,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            int vertical = input.VerticalDirection;
            bool holdingDown = vertical < 0;

            // Ưu tiên: Tuyệt kỹ > Đặc biệt > Ném > Mạnh > Vừa > Nhẹ.
            if (SpecialSystem.TryStartSuper(state, ref fighter, playerNumber, history, moveSet, currentTick, eventTick, events))
            {
                return;
            }

            if (SpecialSystem.TryStartSpecial(state, ref fighter, playerNumber, input, history, moveSet, currentTick, eventTick, events, out bool blockedProjectile))
            {
                return;
            }

            if (!blockedProjectile)
            {
                if (ThrowSystem.TryStartThrow(ref fighter, history, currentTick))
                {
                    return;
                }

                if (AttackSystem.TryStartGroundAttack(ref fighter, playerNumber, history, moveSet, holdingDown, currentTick, eventTick, events))
                {
                    return;
                }
            }

            if (holdingDown)
            {
                if (fighter.Action != FighterAction.Crouching)
                {
                    fighter.Action = FighterAction.Crouching;
                    fighter.ActionTick = 1;
                }
                else
                {
                    fighter.ActionTick++;
                }

                fighter.VelX = 0;
                fighter.VelY = 0;
                return;
            }

            if (vertical > 0)
            {
                fighter.Action = FighterAction.JumpSquat;
                fighter.ActionTick = 1;
                fighter.VelX = 0;
                fighter.VelY = 0;
                fighter.PendingJumpVelX = StageBounds.ComputeJumpHorizontalVelocity(input, fighter.FacingRight);
                return;
            }

            if (fighter.Action != FighterAction.Standing)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 1;
            }
            else
            {
                fighter.ActionTick++;
            }

            fighter.VelX = StageBounds.ComputeWalkVelocity(input, fighter.FacingRight);
            fighter.VelY = 0;
        }

        internal static void IntegrateMovement(
            ref FighterState fighter,
            int playerNumber,
            int eventTick,
            List<CombatEvent> events)
        {
            if (fighter.Action == FighterAction.KoLaunched ||
                (fighter.Action == FighterAction.KnockedDown && fighter.Health <= 0))
            {
                return;
            }

            if (AttackSystem.IsAirborneState(fighter))
            {
                fighter.Y += fighter.VelY;
                fighter.VelY -= MoveConfig.Gravity;
                fighter.X += fighter.VelX;

                if (fighter.Y <= 0)
                {
                    fighter.Y = 0;
                    fighter.VelX = 0;
                    fighter.VelY = 0;
                    AttackSystem.CancelAirAttackOnLanding(ref fighter);
                    fighter.Action = FighterAction.Landing;
                    fighter.ActionTick = 0;

                    events.Add(new CombatEvent(
                        CombatEventType.Landed,
                        playerNumber,
                        0,
                        AttackStrength.None,
                        StageBounds.ClampToStage(fighter.X),
                        0,
                        eventTick));
                }

                return;
            }

            fighter.X += fighter.VelX;
        }
    }
}
