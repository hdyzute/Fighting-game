using System.Collections.Generic;

namespace GamePK.Combat
{
    public static class SpecialSystem
    {
        public static bool IsInvulnerable(FighterState fighter)
        {
            return fighter.Action == FighterAction.Attacking &&
                   fighter.CurrentMove != null &&
                   fighter.CurrentMove.InvulnerableTicks > 0 &&
                   fighter.ActionTick >= 1 &&
                   fighter.ActionTick <= fighter.CurrentMove.InvulnerableTicks;
        }

        internal static int ComputeMoveVelX(FighterState fighter)
        {
            if (fighter.Action != FighterAction.Attacking || fighter.CurrentMove == null)
            {
                return 0;
            }

            MoveData move = fighter.CurrentMove;
            if (move.ForwardSpeed <= 0 ||
                fighter.ActionTick < move.ForwardStartTick ||
                fighter.ActionTick > move.ForwardEndTick)
            {
                return 0;
            }

            return (fighter.FacingRight ? 1 : -1) * move.ForwardSpeed;
        }

        internal static bool CanBeCanceledToSpecial(FighterState fighter)
        {
            if (fighter.CurrentMoveKind != MoveKind.Normal || fighter.CurrentAttackStance == AttackStance.Airborne)
            {
                return false;
            }

            // Không hủy từ Ngồi Mạnh.
            if (fighter.CurrentAttackStance == AttackStance.Crouching &&
                fighter.CurrentMoveStrength == AttackStrength.Heavy)
            {
                return false;
            }

            return true;
        }

        internal static bool CanBeCanceledToSuper(FighterState fighter)
        {
            return CanBeCanceledToSpecial(fighter) || MeterSystem.IsSpecial(fighter.CurrentMoveKind);
        }

        internal static bool TryStartSuper(
            MatchState state,
            ref FighterState fighter,
            int playerNumber,
            InputHistory history,
            MoveSet moveSet,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            if (history == null || moveSet == null || moveSet.Super == null || !MeterSystem.CanUseSuper(fighter))
            {
                return false;
            }

            int pressTick = history.FindLatestPressTick(InputButtons.Super, MoveConfig.InputBufferTicks, currentTick);
            if (pressTick <= fighter.LastConsumedAttackTick)
            {
                return false;
            }

            StartSuperMove(state, ref fighter, playerNumber, moveSet.Super, pressTick, eventTick, events, startedViaChainCancel: false);
            return true;
        }

        internal static bool TryStartSpecial(
            MatchState state,
            ref FighterState fighter,
            int playerNumber,
            FrameInput input,
            InputHistory history,
            MoveSet moveSet,
            int currentTick,
            int eventTick,
            List<CombatEvent> events,
            out bool blockedByActiveProjectile)
        {
            blockedByActiveProjectile = false;
            if (history == null || moveSet == null)
            {
                return false;
            }

            int pressTick = history.FindLatestPressTick(InputButtons.Special, MoveConfig.InputBufferTicks, currentTick);
            if (pressTick <= fighter.LastConsumedAttackTick)
            {
                return false;
            }

            return TryExecuteSpecial(
                state,
                ref fighter,
                playerNumber,
                input,
                moveSet,
                pressTick,
                eventTick,
                events,
                startedViaChainCancel: false,
                out blockedByActiveProjectile);
        }

        internal static bool TryCancel(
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
            if (fighter.Action != FighterAction.Attacking ||
                fighter.CurrentAttackStance == AttackStance.Airborne ||
                !fighter.HasHitCurrentMove ||
                fighter.ChainCancelTicksRemaining <= 0 ||
                history == null ||
                moveSet == null)
            {
                return false;
            }

            int earliestTick = fighter.LastContactTick - MoveConfig.InputBufferTicks;
            if (earliestTick < 0)
            {
                earliestTick = 0;
            }

            int searchTicks = currentTick - earliestTick + 1;
            if (searchTicks <= 0)
            {
                return false;
            }

            // Ưu tiên 1: hủy sang Tuyệt kỹ (từ đòn đất trừ Ngồi Mạnh, hoặc từ chiêu đặc biệt đã chạm).
            if (CanBeCanceledToSuper(fighter) && moveSet.Super != null && MeterSystem.CanUseSuper(fighter))
            {
                int superPress = history.FindLatestPressTick(InputButtons.Super, searchTicks, currentTick);
                if (superPress >= earliestTick && superPress > fighter.LastConsumedAttackTick)
                {
                    StartSuperMove(state, ref fighter, playerNumber, moveSet.Super, superPress, eventTick, events, startedViaChainCancel: true);
                    return true;
                }
            }

            // Ưu tiên 2: hủy sang Chiêu đặc biệt (chỉ từ đòn đất Nhẹ/Vừa/Mạnh, trừ Ngồi Mạnh).
            if (CanBeCanceledToSpecial(fighter))
            {
                int specialPress = history.FindLatestPressTick(InputButtons.Special, searchTicks, currentTick);
                if (specialPress >= earliestTick && specialPress > fighter.LastConsumedAttackTick)
                {
                    if (TryExecuteSpecial(
                        state,
                        ref fighter,
                        playerNumber,
                        input,
                        moveSet,
                        specialPress,
                        eventTick,
                        events,
                        startedViaChainCancel: true,
                        out _))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool TryExecuteSpecial(
            MatchState state,
            ref FighterState fighter,
            int playerNumber,
            FrameInput input,
            MoveSet moveSet,
            int pressTick,
            int eventTick,
            List<CombatEvent> events,
            bool startedViaChainCancel,
            out bool blockedByActiveProjectile)
        {
            blockedByActiveProjectile = false;

            MoveKind kind;
            MoveData move;
            AttackStrength strength;

            if (input.VerticalDirection < 0)
            {
                kind = MoveKind.SpecialAntiAir;
                move = moveSet.AntiAir;
                strength = AttackStrength.Heavy;
            }
            else
            {
                int forwardDir = fighter.FacingRight ? 1 : -1;
                if (input.HorizontalDirection == forwardDir)
                {
                    kind = MoveKind.SpecialRush;
                    move = moveSet.Rush;
                    strength = AttackStrength.Heavy;
                }
                else
                {
                    kind = MoveKind.SpecialProjectile;
                    move = moveSet.Projectile;
                    strength = AttackStrength.Medium;
                }
            }

            if (move == null)
            {
                return false;
            }

            if (kind == MoveKind.SpecialProjectile && HasActiveProjectile(state, playerNumber))
            {
                blockedByActiveProjectile = true;
                fighter.LastConsumedAttackTick = pressTick;
                return false;
            }

            StartMoveCore(ref fighter, move, strength, kind, pressTick, startedViaChainCancel);
            MeterSystem.OnSpecialStarted(ref fighter);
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

        private static void StartSuperMove(
            MatchState state,
            ref FighterState fighter,
            int playerNumber,
            MoveData superMove,
            int pressTick,
            int eventTick,
            List<CombatEvent> events,
            bool startedViaChainCancel)
        {
            MeterSystem.SpendSuper(ref fighter);
            StartMoveCore(ref fighter, superMove, AttackStrength.Heavy, MoveKind.Super, pressTick, startedViaChainCancel);

            state.SuperFreezeTicks = CombatConfig.SuperFreezeTicks;
            state.SuperFreezeCaster = playerNumber;

            events.Add(new CombatEvent(
                CombatEventType.AttackStarted,
                playerNumber,
                0,
                AttackStrength.Heavy,
                fighter.X,
                fighter.Y,
                eventTick));
            events.Add(new CombatEvent(
                CombatEventType.SuperActivated,
                playerNumber,
                0,
                AttackStrength.Heavy,
                fighter.X,
                fighter.Y,
                eventTick));
        }

        private static void StartMoveCore(
            ref FighterState fighter,
            MoveData move,
            AttackStrength strength,
            MoveKind kind,
            int pressTick,
            bool startedViaChainCancel)
        {
            fighter.Action = FighterAction.Attacking;
            fighter.ActionTick = 1;
            fighter.CurrentMove = move;
            fighter.CurrentMoveStrength = strength;
            fighter.CurrentAttackStance = AttackStance.Standing;
            fighter.CurrentMoveKind = kind;
            fighter.HasHitCurrentMove = false;
            fighter.LastContactTick = -1;
            fighter.ChainCancelTicksRemaining = 0;
            fighter.StartedViaChainCancel = startedViaChainCancel;
            fighter.LastConsumedAttackTick = pressTick;
            fighter.VelX = ComputeMoveVelX(fighter);
            fighter.VelY = 0;
        }

        private static bool HasActiveProjectile(MatchState state, int playerNumber)
        {
            return playerNumber == 1 ? state.P1Projectile.Active : state.P2Projectile.Active;
        }
    }
}
