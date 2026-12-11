namespace GamePK.Combat
{
    public static class ComboScaling
    {
        public static int GetPercent(int comboHitNumber)
        {
            if (comboHitNumber <= 2)
            {
                return 100;
            }

            int pct = 110 - (10 * comboHitNumber);
            return pct > 30 ? pct : 30;
        }

        public static int ScaleDamage(int baseDamage, int comboHitNumber)
        {
            if (baseDamage <= 0)
            {
                return 0;
            }

            int pct = GetPercent(comboHitNumber);
            int scaled = (baseDamage * pct) / 100;
            return scaled > 1 ? scaled : 1;
        }
    }
}
