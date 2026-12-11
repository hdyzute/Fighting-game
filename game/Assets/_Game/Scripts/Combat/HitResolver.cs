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

        internal static int ResolveHits(ref FighterState p1, ref FighterState p2)
        {
            // Dò trúng cho cả hai trước để hỗ trợ đổi đòn cùng tick.
            Box? p1Hitbox = GetActiveHitbox(p1);
            Box? p2Hitbox = GetActiveHitbox(p2);

            Box p1Hurtbox = GetHurtbox(p1);
            Box p2Hurtbox = GetHurtbox(p2);

            bool p1HitsP2 = p1Hitbox.HasValue && p1Hitbox.Value.Overlaps(p2Hurtbox);
            bool p2HitsP1 = p2Hitbox.HasValue && p2Hitbox.Value.Overlaps(p1Hurtbox);

            MoveData p1Move = p1HitsP2 ? p1.CurrentMove : null;
            MoveData p2Move = p2HitsP1 ? p2.CurrentMove : null;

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
                if (p2Move.Hitstop > maxHitstop)
                {
                    maxHitstop = p2Move.Hitstop;
                }
            }

            return maxHitstop;
        }

        internal static void CheckKO(MatchState state, FighterState p1, FighterState p2)
        {
            bool p1Dead = p1.Health <= 0;
            bool p2Dead = p2.Health <= 0;
            if (!p1Dead && !p2Dead)
            {
                return;
            }

            state.IsOver = true;
            if (p1Dead && p2Dead)
            {
                state.Winner = MatchWinner.None;
            }
            else if (p2Dead)
            {
                state.Winner = MatchWinner.Player1;
            }
            else
            {
                state.Winner = MatchWinner.Player2;
            }
        }

        private static void ApplyHit(ref FighterState defender, MoveData move, int awayDir)
        {
            int newHealth = defender.Health - move.Damage;
            defender.Health = newHealth > 0 ? newHealth : 0;
            defender.CurrentMove = null;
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
