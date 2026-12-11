namespace GamePK.Combat
{
    public static class MeterSystem
    {
        public static void AddMeter(ref FighterState fighter, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            int next = fighter.Meter + amount;
            fighter.Meter = next > CombatConfig.MaxMeter ? CombatConfig.MaxMeter : next;
        }

        public static bool CanUseSuper(FighterState fighter)
        {
            return fighter.Meter >= CombatConfig.MaxMeter;
        }

        internal static void SpendSuper(ref FighterState fighter)
        {
            fighter.Meter = 0;
        }

        internal static void OnSpecialStarted(ref FighterState caster)
        {
            AddMeter(ref caster, CombatConfig.MeterSpecialStart);
        }

        internal static void OnMeleeHit(ref FighterState attacker, ref FighterState defender, MoveKind moveKind)
        {
            if (moveKind == MoveKind.Super)
            {
                return;
            }

            if (IsSpecial(moveKind))
            {
                AddMeter(ref attacker, CombatConfig.MeterSpecialHitAttacker);
                AddMeter(ref defender, CombatConfig.MeterSpecialHitDefender);
            }
            else if (moveKind == MoveKind.Normal)
            {
                AddMeter(ref attacker, CombatConfig.MeterNormalHitAttacker);
                AddMeter(ref defender, CombatConfig.MeterNormalHitDefender);
            }
        }

        internal static void OnMeleeBlocked(ref FighterState attacker, ref FighterState defender, MoveKind moveKind)
        {
            if (moveKind == MoveKind.Super)
            {
                return;
            }

            if (IsSpecial(moveKind))
            {
                AddMeter(ref attacker, CombatConfig.MeterSpecialBlockAttacker);
                AddMeter(ref defender, CombatConfig.MeterSpecialBlockDefender);
            }
            else if (moveKind == MoveKind.Normal)
            {
                AddMeter(ref attacker, CombatConfig.MeterNormalBlockAttacker);
                AddMeter(ref defender, CombatConfig.MeterNormalBlockDefender);
            }
        }

        internal static void OnSpecialHit(ref FighterState attacker, ref FighterState defender)
        {
            AddMeter(ref attacker, CombatConfig.MeterSpecialHitAttacker);
            AddMeter(ref defender, CombatConfig.MeterSpecialHitDefender);
        }

        internal static void OnSpecialBlocked(ref FighterState attacker, ref FighterState defender)
        {
            AddMeter(ref attacker, CombatConfig.MeterSpecialBlockAttacker);
            AddMeter(ref defender, CombatConfig.MeterSpecialBlockDefender);
        }

        internal static void OnThrowLand(ref FighterState thrower, ref FighterState victim)
        {
            AddMeter(ref thrower, CombatConfig.MeterThrowHitAttacker);
            AddMeter(ref victim, CombatConfig.MeterThrowHitDefender);
        }

        internal static bool IsSpecial(MoveKind kind)
        {
            return kind == MoveKind.SpecialProjectile ||
                   kind == MoveKind.SpecialRush ||
                   kind == MoveKind.SpecialAntiAir;
        }
    }
}
