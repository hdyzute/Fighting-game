namespace GamePK.Combat
{
    public static class MoveConfig
    {
        public const int WalkForwardSpeed = 50;
        public const int WalkBackwardSpeed = 40;
        public const int PushboxWidth = 600;
        public const int PushboxHalfWidth = PushboxWidth / 2;
        public const int StageMinX = -7500;
        public const int StageMaxX = 7500;
        public const int MaxFighterDistance = 7000;

        public const int JumpSquatTicks = 4;
        public const int JumpVelocity = 160;
        public const int Gravity = 8;
        public const int JumpForwardSpeed = 45;
        public const int JumpBackSpeed = 40;
        public const int LandingTicks = 3;
        public const int PushMaxHeight = 800;
        public const int InputHistoryLength = 32;
        public const int InputBufferTicks = 4;
    }
}
