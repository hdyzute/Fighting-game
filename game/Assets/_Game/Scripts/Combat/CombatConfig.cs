namespace GamePK.Combat
{
    public static class CombatConfig
    {
        public const int MaxHealth = 10000;
        public const int HurtboxWidth = 700;
        public const int StandingHurtboxHeight = 1800;
        public const int CrouchingHurtboxHeight = 1100;
        public const int AirborneHurtboxHeight = 1500;
        public const int PushbackTicks = 10;
        public const int AirHitVelX = 30;

        public const int KoHitstop = 40;
        public const int KoLaunchVelX = 70;
        public const int KoLaunchVelY = 140;
        public const int KnockdownTicks = 50;
        public const int ChainCancelWindowTicks = 8;
    }
}
