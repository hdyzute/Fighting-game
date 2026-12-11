using System.Collections.Generic;

namespace GamePK.Combat
{
    public static class HitResolver
    {
        public static Box GetHurtbox(FighterState fighter)
        {
            int height;
            switch (fighter.Action)
            {
                case FighterAction.Crouching:
                case FighterAction.JumpSquat:
                    height = CombatConfig.CrouchingHurtboxHeight;
                    break;
                case FighterAction.Airborne:
                case FighterAction.AirHitstun:
                case FighterAction.KoLaunched:
                    height = CombatConfig.AirborneHurtboxHeight;
                    break;
                default:
                    height = CombatConfig.StandingHurtboxHeight;
                    break;
            }

            return new Box(fighter.X, fighter.Y, CombatConfig.HurtboxWidth, height);
        }

        public static Box GetPushbox(FighterState fighter)
        {
            return new Box(fighter.X, fighter.Y, MoveConfig.PushboxWidth, MoveConfig.PushMaxHeight);
        }

        public static Box? GetAttackHitboxWorld(FighterState fighter)
        {
            if (fighter.Action != FighterAction.Attacking || fighter.CurrentMove == null)
            {
                return null;
            }

            return fighter.CurrentMove.Hitbox.ToWorld(fighter.X, fighter.Y, fighter.FacingRight);
        }

        public static Box? GetActiveHitbox(FighterState fighter)
        {
            if (fighter.HasHitCurrentMove || AttackSystem.GetPhase(fighter) != AttackPhase.Active)
            {
                return null;
            }

            return fighter.CurrentMove.Hitbox.ToWorld(fighter.X, fighter.Y, fighter.FacingRight);
        }

        internal static void ResolveHitsAndKO(
            MatchState state,
            ref FighterState p1,
            ref FighterState p2,
            int eventTick,
            List<CombatEvent> events)
        {
            // Dò trúng cho cả hai trước để hỗ trợ đổi đòn cùng tick.
            Box? p1Hitbox = GetActiveHitbox(p1);
            Box? p2Hitbox = GetActiveHitbox(p2);

            Box p1Hurtbox = GetHurtbox(p1);
            Box p2Hurtbox = GetHurtbox(p2);

            int p1HitX = 0, p1HitY = 0;
            int p2HitX = 0, p2HitY = 0;

            bool p1HitsP2 = p1Hitbox.HasValue && p1Hitbox.Value.TryGetIntersectionCenter(p2Hurtbox, out p1HitX, out p1HitY);
            bool p2HitsP1 = p2Hitbox.HasValue && p2Hitbox.Value.TryGetIntersectionCenter(p1Hurtbox, out p2HitX, out p2HitY);

            MoveData p1Move = p1HitsP2 ? p1.CurrentMove : null;
            MoveData p2Move = p2HitsP1 ? p2.CurrentMove : null;
            AttackStrength p1Strength = p1HitsP2 ? p1.CurrentMoveStrength : AttackStrength.None;
            AttackStrength p2Strength = p2HitsP1 ? p2.CurrentMoveStrength : AttackStrength.None;

            int p1XBefore = p1.X;
            int p2XBefore = p2.X;
            bool p1FacingBefore = p1.FacingRight;
            bool p2FacingBefore = p2.FacingRight;

            int maxHitstop = 0;

            if (p1HitsP2 && p1Move != null)
            {
                p1.HasHitCurrentMove = true;
                int awayDir = ComputeAwayDirection(p1XBefore, p2XBefore, p1FacingBefore);
                ApplyHit(ref p2, p1Move, awayDir);
                events.Add(new CombatEvent(
                    CombatEventType.Hit,
                    1,
                    2,
                    p1Strength,
                    p1HitX,
                    p1HitY,
                    eventTick));

                if (p1Move.Hitstop > maxHitstop)
                {
                    maxHitstop = p1Move.Hitstop;
                }
            }

            if (p2HitsP1 && p2Move != null)
            {
                p2.HasHitCurrentMove = true;
                int awayDir = ComputeAwayDirection(p2XBefore, p1XBefore, p2FacingBefore);
                ApplyHit(ref p1, p2Move, awayDir);
                events.Add(new CombatEvent(
                    CombatEventType.Hit,
                    2,
                    1,
                    p2Strength,
                    p2HitX,
                    p2HitY,
                    eventTick));

                if (p2Move.Hitstop > maxHitstop)
                {
                    maxHitstop = p2Move.Hitstop;
                }
            }

            bool p1Dead = p1.Health <= 0;
            bool p2Dead = p2.Health <= 0;

            if (p1Dead || p2Dead)
            {
                state.IsOver = true;
                state.HitstopTicks = CombatConfig.KoHitstop;

                if (p1Dead)
                {
                    int awayDir = ComputeAwayDirection(p2XBefore, p1XBefore, p2FacingBefore);
                    LaunchForKO(ref p1, awayDir);
                }

                if (p2Dead)
                {
                    int awayDir = ComputeAwayDirection(p1XBefore, p2XBefore, p1FacingBefore);
                    LaunchForKO(ref p2, awayDir);
                }

                if (p1Dead && p2Dead)
                {
                    state.Winner = MatchWinner.None;
                    int koX = p1HitsP2 && p2HitsP1 ? (p1HitX + p2HitX) / 2 : (p1.X + p2.X) / 2;
                    int koY = p1HitsP2 && p2HitsP1 ? (p1HitY + p2HitY) / 2 : (p1.Y + p2.Y) / 2;
                    AttackStrength koStrength = p1Strength >= p2Strength ? p1Strength : p2Strength;
                    events.Add(new CombatEvent(CombatEventType.KO, 0, 0, koStrength, koX, koY, eventTick));
                }
                else if (p2Dead)
                {
                    state.Winner = MatchWinner.Player1;
                    int koX = p1HitsP2 ? p1HitX : p2.X;
                    int koY = p1HitsP2 ? p1HitY : p2.Y;
                    events.Add(new CombatEvent(CombatEventType.KO, 1, 2, p1Strength, koX, koY, eventTick));
                }
                else
                {
                    state.Winner = MatchWinner.Player2;
                    int koX = p2HitsP1 ? p2HitX : p1.X;
                    int koY = p2HitsP1 ? p2HitY : p1.Y;
                    events.Add(new CombatEvent(CombatEventType.KO, 2, 1, p2Strength, koX, koY, eventTick));
                }

                return;
            }

            if (maxHitstop > 0)
            {
                state.HitstopTicks = maxHitstop;
            }
        }

        private static void ApplyHit(ref FighterState defender, MoveData move, int awayDir)
        {
            int newHealth = defender.Health - move.Damage;
            defender.Health = newHealth > 0 ? newHealth : 0;
            defender.CurrentMove = null;
            defender.CurrentMoveStrength = AttackStrength.None;
            defender.HasHitCurrentMove = false;
            defender.WasHitInCurrentHitstop = true;
            defender.PendingJumpVelX = 0;

            bool isAirborne = defender.Action == FighterAction.Airborne ||
                              defender.Action == FighterAction.AirHitstun ||
                              defender.Y > 0;

            if (isAirborne)
            {
                defender.Action = FighterAction.AirHitstun;
                defender.ActionTick = 0;
                defender.HitstunDuration = 0;
                defender.VelX = awayDir * CombatConfig.AirHitVelX;
                defender.VelY = 0;
                defender.PushbackTicksRemaining = 0;
                defender.PushbackPerTick = 0;
                defender.PushbackFirstTickExtra = 0;
                defender.PushbackDir = 0;
                return;
            }

            defender.Action = FighterAction.Hitstun;
            defender.ActionTick = 0;
            defender.HitstunDuration = move.Hitstun;
            defender.VelX = 0;
            defender.VelY = 0;

            if (move.Pushback > 0)
            {
                defender.PushbackTicksRemaining = CombatConfig.PushbackTicks;
                defender.PushbackPerTick = move.Pushback / CombatConfig.PushbackTicks;
                defender.PushbackFirstTickExtra = move.Pushback % CombatConfig.PushbackTicks;
                defender.PushbackDir = awayDir;
            }
            else
            {
                defender.PushbackTicksRemaining = 0;
                defender.PushbackPerTick = 0;
                defender.PushbackFirstTickExtra = 0;
                defender.PushbackDir = 0;
            }
        }

        private static void LaunchForKO(ref FighterState loser, int awayDir)
        {
            loser.Action = FighterAction.KoLaunched;
            loser.ActionTick = 0;
            loser.CurrentMove = null;
            loser.CurrentMoveStrength = AttackStrength.None;
            loser.HasHitCurrentMove = false;
            loser.HitstunDuration = 0;
            loser.VelX = awayDir * CombatConfig.KoLaunchVelX;
            loser.VelY = CombatConfig.KoLaunchVelY;
            loser.PushbackTicksRemaining = 0;
            loser.PushbackPerTick = 0;
            loser.PushbackFirstTickExtra = 0;
            loser.PushbackDir = 0;
        }

        private static int ComputeAwayDirection(int attackerX, int defenderX, bool attackerFacingRight)
        {
            if (defenderX > attackerX)
            {
                return 1;
            }

            if (defenderX < attackerX)
            {
                return -1;
            }

            return attackerFacingRight ? 1 : -1;
        }
    }
}
