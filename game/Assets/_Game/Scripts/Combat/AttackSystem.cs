using System.Collections.Generic;

namespace GamePK.Combat
{
    public static partial class AttackSystem
    {
        public static AttackPhase GetPhase(FighterState fighter)
        {
            if (fighter.Action != FighterAction.Attacking || fighter.CurrentMove == null)
            {
                return AttackPhase.None;
            }

            MoveData move = fighter.CurrentMove;
            if (fighter.ActionTick < move.ActiveStartTick)
            {
                return AttackPhase.Startup;
            }

            if (fighter.ActionTick <= move.ActiveEndTick)
            {
                return AttackPhase.Active;
            }

            return AttackPhase.Recovery;
        }

        internal static bool IsAirborneState(FighterState fighter)
        {
            return fighter.Action == FighterAction.Airborne ||
                   fighter.Action == FighterAction.AirHitstun ||
                   (fighter.Action == FighterAction.Attacking && fighter.CurrentAttackStance == AttackStance.Airborne);
        }

        internal static bool TryStartGroundAttack(
            ref FighterState fighter,
            int playerNumber,
            InputHistory history,
            MoveSet moveSet,
            bool isCrouching,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            if (moveSet == null || history == null)
            {
                return false;
            }

            MoveData heavy = isCrouching ? moveSet.CrouchHeavy : moveSet.Heavy;
            MoveData medium = isCrouching ? moveSet.CrouchMedium : moveSet.Medium;
            MoveData light = isCrouching ? moveSet.CrouchLight : moveSet.Light;
            AttackStance stance = isCrouching ? AttackStance.Crouching : AttackStance.Standing;

            // Ưu tiên: Mạnh > Vừa > Nhẹ. Ô null thì bỏ qua, không thay bằng đòn đứng.
            if (TryStartMove(ref fighter, playerNumber, history, heavy, InputButtons.Heavy, AttackStrength.Heavy, stance, currentTick, eventTick, events))
            {
                return true;
            }

            if (TryStartMove(ref fighter, playerNumber, history, medium, InputButtons.Medium, AttackStrength.Medium, stance, currentTick, eventTick, events))
            {
                return true;
            }

            if (TryStartMove(ref fighter, playerNumber, history, light, InputButtons.Light, AttackStrength.Light, stance, currentTick, eventTick, events))
            {
                return true;
            }

            return false;
        }

        internal static void AdvanceAirborne(
            ref FighterState fighter,
            int playerNumber,
            InputHistory history,
            MoveSet moveSet,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            if (!fighter.HasUsedAirAttack && moveSet != null && history != null)
            {
                if (TryStartMove(ref fighter, playerNumber, history, moveSet.AirHeavy, InputButtons.Heavy, AttackStrength.Heavy, AttackStance.Airborne, currentTick, eventTick, events) ||
                    TryStartMove(ref fighter, playerNumber, history, moveSet.AirMedium, InputButtons.Medium, AttackStrength.Medium, AttackStance.Airborne, currentTick, eventTick, events) ||
                    TryStartMove(ref fighter, playerNumber, history, moveSet.AirLight, InputButtons.Light, AttackStrength.Light, AttackStance.Airborne, currentTick, eventTick, events))
                {
                    fighter.HasUsedAirAttack = true;
                    return;
                }
            }

            fighter.ActionTick++;
        }

        internal static bool TryChainCancel(
            ref FighterState fighter,
            int playerNumber,
            FrameInput input,
            InputHistory history,
            MoveSet moveSet,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            if (fighter.Action != FighterAction.Attacking ||
                fighter.CurrentAttackStance == AttackStance.Airborne ||
                !fighter.HasHitCurrentMove ||
                fighter.ChainCancelTicksRemaining <= 0)
            {
                return false;
            }

            if (fighter.CurrentMoveKind == MoveKind.Normal && history != null && moveSet != null)
            {
                bool holdingDown = input.VerticalDirection < 0;
                AttackStance nextStance = holdingDown ? AttackStance.Crouching : AttackStance.Standing;
                int earliestTick = fighter.LastContactTick - MoveConfig.InputBufferTicks;
                if (earliestTick < 0)
                {
                    earliestTick = 0;
                }

                int searchTicks = currentTick - earliestTick + 1;
                if (searchTicks > 0)
                {
                    AttackStrength currentStrength = fighter.CurrentMoveStrength;
                    MoveData heavy = holdingDown ? moveSet.CrouchHeavy : moveSet.Heavy;
                    MoveData medium = holdingDown ? moveSet.CrouchMedium : moveSet.Medium;

                    if ((currentStrength == AttackStrength.Light || currentStrength == AttackStrength.Medium) &&
                        TryStartMoveInWindow(ref fighter, playerNumber, history, heavy, InputButtons.Heavy, AttackStrength.Heavy, nextStance, earliestTick, searchTicks, currentTick, eventTick, events, startedViaChainCancel: true))
                    {
                        return true;
                    }

                    if (currentStrength == AttackStrength.Light &&
                        TryStartMoveInWindow(ref fighter, playerNumber, history, medium, InputButtons.Medium, AttackStrength.Medium, nextStance, earliestTick, searchTicks, currentTick, eventTick, events, startedViaChainCancel: true))
                    {
                        return true;
                    }
                }
            }

            fighter.ChainCancelTicksRemaining--;
            return false;
        }

        private static bool TryStartMove(
            ref FighterState fighter,
            int playerNumber,
            InputHistory history,
            MoveData move,
            InputButtons button,
            AttackStrength strength,
            AttackStance stance,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            return TryStartMoveInWindow(
                ref fighter,
                playerNumber,
                history,
                move,
                button,
                strength,
                stance,
                earliestTick: 0,
                searchTicks: MoveConfig.InputBufferTicks,
                currentTick: currentTick,
                eventTick: eventTick,
                events: events);
        }

        private static bool TryStartMoveInWindow(
            ref FighterState fighter,
            int playerNumber,
            InputHistory history,
            MoveData move,
            InputButtons button,
            AttackStrength strength,
            AttackStance stance,
            int earliestTick,
            int searchTicks,
            int currentTick,
            int eventTick,
            List<CombatEvent> events,
            bool startedViaChainCancel = false)
        {
            if (move == null)
            {
                return false;
            }

            int pressTick = history.FindLatestPressTick(button, searchTicks, currentTick);
            if (pressTick < earliestTick || pressTick <= fighter.LastConsumedAttackTick)
            {
                return false;
            }

            fighter.Action = FighterAction.Attacking;
            fighter.ActionTick = 1;
            fighter.CurrentMove = move;
            fighter.CurrentMoveStrength = strength;
            fighter.CurrentAttackStance = stance;
            fighter.CurrentMoveKind = MoveKind.Normal;
            fighter.HasHitCurrentMove = false;
            fighter.LastContactTick = -1;
            fighter.ChainCancelTicksRemaining = 0;
            fighter.StartedViaChainCancel = startedViaChainCancel;
            fighter.LastConsumedAttackTick = pressTick;

            if (stance != AttackStance.Airborne)
            {
                fighter.VelX = 0;
                fighter.VelY = 0;
            }

            events.Add(new CombatEvent(
                CombatEventType.AttackStarted,
                playerNumber,
                0,
                strength,
                fighter.X,
                fighter.Y,
                eventTick));

            return true;
        }
    }
}
