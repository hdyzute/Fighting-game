namespace GamePK.Combat
{
    public struct FighterState
    {
        public int X { get; internal set; }
        public int Y { get; internal set; }
        public bool FacingRight { get; internal set; }

        internal FighterState(int x, int y, bool facingRight)
        {
            X = x;
            Y = y;
            FacingRight = facingRight;
        }
    }
}
