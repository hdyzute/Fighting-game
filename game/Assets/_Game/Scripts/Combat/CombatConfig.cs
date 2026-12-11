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

        public const int ThrowStartup = 5;
        public const int ThrowActive = 2;
        public const int ThrowWhiffRecovery = 25;
        public const int ThrowTotalWhiffTicks = ThrowStartup - 1 + ThrowActive + ThrowWhiffRecovery;
        public const int ThrowRange = 850;
        public const int ThrowDamage = 1200;
        public const int ThrowAnimTicks = 30;
        public const int ThrowTechWindow = 10;
        public const int ThrowLandDistance = 1100;
        public const int ThrowRecovery = 30;
        public const int ThrowTechSeparation = 1200;
        public const int ThrowTechRecovery = 18;

        public const int TrainingRegenFreeTicks = 60;
        public const int TrainingKoResetTicks = 60;
        public const int DummyBlockAfterHitResetTicks = 60;
        public const int DummyThrowTechAnimTick = 3;

        public const int MaxMeter = 1000;
        public const int SuperFreezeTicks = 40;
        public const int SuperComboMinPercent = 50;
        public const int NormalComboMinPercent = 30;

        public const int MeterNormalHitAttacker = 50;
        public const int MeterNormalHitDefender = 25;
        public const int MeterNormalBlockAttacker = 25;
        public const int MeterNormalBlockDefender = 12;
        public const int MeterSpecialHitAttacker = 80;
        public const int MeterSpecialHitDefender = 40;
        public const int MeterSpecialBlockAttacker = 40;
        public const int MeterSpecialBlockDefender = 20;
        public const int MeterSpecialStart = 20;
        public const int MeterThrowHitAttacker = 80;
        public const int MeterThrowHitDefender = 40;
    }
}
