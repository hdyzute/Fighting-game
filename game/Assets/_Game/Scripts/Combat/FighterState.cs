namespace GamePK.Combat
{
    public struct FighterState
    {
        public int X { get; internal set; }
        public int Y { get; internal set; }
        public bool FacingRight { get; internal set; }
        public FighterAction Action { get; internal set; }
        public int ActionTick { get; internal set; }
        public int VelX { get; internal set; }
        public int VelY { get; internal set; }

        internal int PendingJumpVelX { get; set; }

        internal FighterState(int x, int y, bool facingRight)
        {
            X = x;
            Y = y;
            FacingRight = facingRight;
            Action = FighterAction.Standing;
            ActionTick = 0;
            VelX = 0;
            VelY = 0;
            PendingJumpVelX = 0;
        }
    }
}
