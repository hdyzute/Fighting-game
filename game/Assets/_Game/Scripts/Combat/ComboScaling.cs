namespace GamePK.Combat
{
    public static class ComboScaling
    {
        public static int GetPercent(int comboHitNumber)
        {
            return GetPercent(comboHitNumber, CombatConfig.NormalComboMinPercent);
        }

        public static int GetPercent(int comboHitNumber, int minPercent)
        {
            if (comboHitNumber <= 2)
            {
                return 100;
            }

            int pct = 110 - (10 * comboHitNumber);
            return pct > minPercent ? pct : minPercent;
        }

        public static int ScaleDamage(int baseDamage, int comboHitNumber)
        {
            return ScaleDamage(baseDamage, comboHitNumber, CombatConfig.NormalComboMinPercent);
        }

        public static int ScaleDamage(int baseDamage, int comboHitNumber, int minPercent)
        {
            if (baseDamage <= 0)
            {
                return 0;
            }

            int pct = GetPercent(comboHitNumber, minPercent);
            int scaled = (baseDamage * pct) / 100;
            return scaled > 1 ? scaled : 1;
        }
    }
}
