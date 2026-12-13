using System.Collections.Generic;

namespace GamePK.Combat
{
    public static partial class ThrowSystem
    {
        internal static bool AdvanceThrowPair(
            MatchState state,
            ref FighterState p1,
            ref FighterState p2,
            bool allowInputAndHits,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            bool p1Throwing = p1.Action == FighterAction.Throwing && p2.Action == FighterAction.Thrown;
            bool p2Throwing = p2.Action == FighterAction.Throwing && p1.Action == FighterAction.Thrown;
            if (!p1Throwing && !p2Throwing)
            {
                return false;
            }

            p1.ActionTick++;
            p2.ActionTick++;
            p1.VelX = 0;
            p1.VelY = 0;
            p2.VelX = 0;
            p2.VelY = 0;

            if (!allowInputAndHits)
            {
                if (p1.ActionTick >= CombatConfig.ThrowAnimTicks)
                {
                    p1.Action = FighterAction.Standing;
                    p1.ActionTick = 0;
                    p2.Action = FighterAction.Standing;
                    p2.ActionTick = 0;
                }

                return true;
            }

            if (p1Throwing)
            {
                if (p2.ActionTick <= CombatConfig.ThrowTechWindow &&
                    HasThrowTechInput(p2, state.P2InputHistory, currentTick))
                {
                    ExecuteThrowTech(ref p1, ref p2, techerPlayer: 2, otherPlayer: 1, currentTick, eventTick, events);
                    return true;
                }

                if (p1.ActionTick >= CombatConfig.ThrowAnimTicks)
                {
                    FinishThrowLand(state, ref p1, 1, ref p2, 2, eventTick, events);
                }
            }
            else
            {
                if (p1.ActionTick <= CombatConfig.ThrowTechWindow &&
                    HasThrowTechInput(p1, state.P1InputHistory, currentTick))
                {
                    ExecuteThrowTech(ref p1, ref p2, techerPlayer: 1, otherPlayer: 2, currentTick, eventTick, events);
                    return true;
                }

                if (p2.ActionTick >= CombatConfig.ThrowAnimTicks)
                {
                    FinishThrowLand(state, ref p2, 2, ref p1, 1, eventTick, events);
                }
            }

            return true;
        }

        private static void FinishThrowLand(
            MatchState state,
            ref FighterState thrower,
            int throwerNum,
            ref FighterState victim,
            int victimNum,
            int eventTick,
            List<CombatEvent> events)
        {
            int throwDir = thrower.FacingRight ? 1 : -1;
            if (thrower.ThrowBackward)
            {
                throwDir = -throwDir;
            }

            int throwerX = thrower.X;
            int victimX = StageBounds.ClampToStage(throwerX + throwDir * CombatConfig.ThrowLandDistance);

            // Nếu bị chặn sát biên gần người ném, đẩy hai người tách ra theo pushbox.
            if (throwerNum == 1)
            {
                StageBounds.ResolvePushboxOverlap(ref throwerX, ref victimX, thrower.FacingRight);
            }
            else
            {
                StageBounds.ResolvePushboxOverlap(ref victimX, ref throwerX, victim.FacingRight);
            }

            thrower.X = StageBounds.ClampToStage(throwerX);
            victim.X = StageBounds.ClampToStage(victimX);
            victim.Y = 0;

            if (thrower.X != victim.X)
            {
                thrower.FacingRight = thrower.X < victim.X;
            }

            // Ném không giảm sát thương theo combo.
            victim.ComboCount = 1;
            victim.ComboDamage = CombatConfig.ThrowDamage;
            int newHealth = victim.Health - CombatConfig.ThrowDamage;
            victim.Health = newHealth > 0 ? newHealth : 0;
            MeterSystem.OnThrowLand(ref thrower, ref victim);

            events.Add(new CombatEvent(
                CombatEventType.ThrowLand,
                throwerNum,
                victimNum,
                AttackStrength.Heavy,
                victim.X,
                0,
                eventTick));

            SetThrowRecovering(ref thrower, CombatConfig.ThrowRecovery, thrower.LastConsumedAttackTick);

            if (victim.Health <= 0)
            {
                state.IsRoundOver = true;
                state.HitstopTicks = CombatConfig.KoHitstop;
                state.RoundWinner = throwerNum == 1 ? MatchWinner.Player1 : MatchWinner.Player2;

                int awayDir = HitResolver.ComputeAwayDirection(thrower.X, victim.X, thrower.FacingRight);
                HitResolver.LaunchForKO(ref victim, awayDir);

                events.Add(new CombatEvent(
                    CombatEventType.KO,
                    throwerNum,
                    victimNum,
                    AttackStrength.Heavy,
                    victim.X,
                    0,
                    eventTick));
                return;
            }

            victim.Action = FighterAction.KnockedDown;
            victim.ActionTick = 0;
            victim.KnockdownDuration = CombatConfig.KnockdownTicks;
            victim.VelX = 0;
            victim.VelY = 0;
            victim.PushbackTicksRemaining = 0;
            victim.PushbackPerTick = 0;
            victim.PushbackFirstTickExtra = 0;
            victim.PushbackDir = 0;
        }

        private static void SetThrowRecovering(ref FighterState fighter, int duration, int consumedTick)
        {
            fighter.Action = FighterAction.ThrowRecovering;
            fighter.ActionTick = 0;
            fighter.ThrowRecoveryDuration = duration;
            fighter.CurrentMove = null;
            fighter.CurrentMoveStrength = AttackStrength.None;
            fighter.CurrentAttackStance = AttackStance.Standing;
            fighter.CurrentMoveKind = MoveKind.None;
            fighter.HasHitCurrentMove = false;
            fighter.ChainCancelTicksRemaining = 0;
            fighter.VelX = 0;
            fighter.VelY = 0;
            if (consumedTick > fighter.LastConsumedAttackTick)
            {
                fighter.LastConsumedAttackTick = consumedTick;
            }
        }
    }
}
