using System.Collections.Generic;

namespace GamePK.Combat
{
    public static partial class HitResolver
    {
        internal static bool FinalizeKoIfAny(
            MatchState state,
            ref FighterState p1,
            ref FighterState p2,
            FighterState p1Before,
            FighterState p2Before,
            bool p1TouchesP2,
            bool p2TouchesP1,
            AttackStrength p1Strength,
            AttackStrength p2Strength,
            int p1HitX,
            int p1HitY,
            int p2HitX,
            int p2HitY,
            int eventTick,
            List<CombatEvent> events)
        {
            bool p1Dead = p1.Health <= 0;
            bool p2Dead = p2.Health <= 0;
            if (!p1Dead && !p2Dead) return false;

            state.IsRoundOver = true;
            state.HitstopTicks = CombatConfig.KoHitstop;
            if (p1Dead) LaunchForKO(ref p1, ComputeAwayDirection(p2Before.X, p1Before.X, p2Before.FacingRight));
            if (p2Dead) LaunchForKO(ref p2, ComputeAwayDirection(p1Before.X, p2Before.X, p1Before.FacingRight));

            if (p1Dead && p2Dead)
            {
                state.RoundWinner = MatchWinner.None;
                int koX = p1TouchesP2 && p2TouchesP1 ? (p1HitX + p2HitX) / 2 : (p1.X + p2.X) / 2;
                int koY = p1TouchesP2 && p2TouchesP1 ? (p1HitY + p2HitY) / 2 : (p1.Y + p2.Y) / 2;
                events.Add(new CombatEvent(CombatEventType.KO, 0, 0, p1Strength >= p2Strength ? p1Strength : p2Strength, koX, koY, eventTick));
            }
            else if (p2Dead)
            {
                state.RoundWinner = MatchWinner.Player1;
                events.Add(new CombatEvent(CombatEventType.KO, 1, 2, p1Strength, p1TouchesP2 ? p1HitX : p2.X, p1TouchesP2 ? p1HitY : p2.Y, eventTick));
            }
            else
            {
                state.RoundWinner = MatchWinner.Player2;
                events.Add(new CombatEvent(CombatEventType.KO, 2, 1, p2Strength, p2TouchesP1 ? p2HitX : p1.X, p2TouchesP1 ? p2HitY : p1.Y, eventTick));
            }

            return true;
        }

        internal static void ApplyHit(ref FighterState defender, MoveData move, int awayDir, int minScalingPercent)
        {
            bool continuingCombo = defender.Health > 0 &&
                                   (defender.Action == FighterAction.Hitstun ||
                                    defender.Action == FighterAction.AirHitstun ||
                                    defender.Action == FighterAction.KnockedDown);
            if (continuingCombo)
            {
                defender.ComboCount++;
            }
            else
            {
                defender.ComboCount = 1;
                defender.ComboDamage = 0;
            }

            int finalDamage = ComboScaling.ScaleDamage(move.Damage, defender.ComboCount, minScalingPercent);
            defender.ComboDamage += finalDamage;

            int newHealth = defender.Health - finalDamage;
            defender.Health = newHealth > 0 ? newHealth : 0;
            bool isAirborne = AttackSystem.IsAirborneState(defender) || defender.Y > 0;

            defender.CurrentMove = null;
            defender.CurrentMoveStrength = AttackStrength.None;
            defender.CurrentAttackStance = AttackStance.Standing;
            defender.CurrentMoveKind = MoveKind.None;
            defender.HasHitCurrentMove = false;
            defender.HasUsedAirAttack = false;
            defender.LastContactTick = -1;
            defender.ChainCancelTicksRemaining = 0;
            defender.WasHitInCurrentHitstop = true;
            defender.WasBlockedInCurrentHitstop = false;
            defender.IsCrouchBlocking = false;
            defender.BlockstunDuration = 0;
            defender.PendingJumpVelX = 0;

            if (isAirborne)
            {
                defender.Action = FighterAction.AirHitstun;
                defender.ActionTick = 0;
                defender.HitstunDuration = 0;
                defender.KnockdownDuration = 0;
                defender.VelX = awayDir * CombatConfig.AirHitVelX;
                defender.VelY = 0;
                ClearPushback(ref defender);
                return;
            }

            if (move.Knockdown)
            {
                defender.Action = FighterAction.KnockedDown;
                defender.ActionTick = 0;
                defender.HitstunDuration = 0;
                defender.KnockdownDuration = CombatConfig.KnockdownTicks;
                defender.VelX = 0;
                defender.VelY = 0;
                SetupPushback(ref defender, move.Pushback, awayDir);
                return;
            }

            defender.Action = FighterAction.Hitstun;
            defender.ActionTick = 0;
            defender.HitstunDuration = move.Hitstun;
            defender.KnockdownDuration = 0;
            defender.VelX = 0;
            defender.VelY = 0;

            SetupPushback(ref defender, move.Pushback, awayDir);
        }

        private static void SetupPushback(ref FighterState defender, int pushback, int awayDir)
        {
            if (pushback > 0)
            {
                defender.PushbackTicksRemaining = CombatConfig.PushbackTicks;
                defender.PushbackPerTick = pushback / CombatConfig.PushbackTicks;
                defender.PushbackFirstTickExtra = pushback % CombatConfig.PushbackTicks;
                defender.PushbackDir = awayDir;
            }
            else
            {
                ClearPushback(ref defender);
            }
        }

        private static void ClearPushback(ref FighterState defender)
        {
            defender.PushbackTicksRemaining = 0;
            defender.PushbackPerTick = 0;
            defender.PushbackFirstTickExtra = 0;
            defender.PushbackDir = 0;
        }

        internal static void LaunchForKO(ref FighterState loser, int awayDir)
        {
            loser.Action = FighterAction.KoLaunched;
            loser.ActionTick = 0;
            loser.CurrentMove = null;
            loser.CurrentMoveStrength = AttackStrength.None;
            loser.CurrentAttackStance = AttackStance.Standing;
            loser.CurrentMoveKind = MoveKind.None;
            loser.HasHitCurrentMove = false;
            loser.HasUsedAirAttack = false;
            loser.LastContactTick = -1;
            loser.ChainCancelTicksRemaining = 0;
            loser.ThrowRecoveryDuration = 0;
            loser.HitstunDuration = 0;
            loser.BlockstunDuration = 0;
            loser.KnockdownDuration = 0;
            loser.IsCrouchBlocking = false;
            loser.WasBlockedInCurrentHitstop = false;
            loser.VelX = awayDir * CombatConfig.KoLaunchVelX;
            loser.VelY = CombatConfig.KoLaunchVelY;
            ClearPushback(ref loser);
        }
    }
}
