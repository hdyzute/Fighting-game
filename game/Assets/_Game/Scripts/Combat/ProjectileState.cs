namespace GamePK.Combat
{
    public struct ProjectileState
    {
        public bool Active { get; internal set; }
        public int X { get; internal set; }
        public int Y { get; internal set; }
        public int Width { get; internal set; }
        public int Height { get; internal set; }
        public int Speed { get; internal set; }
        public bool FacingRight { get; internal set; }
        public MoveData Move { get; internal set; }
        internal int SpawnTick { get; set; }

        public Box GetHitbox()
        {
            return new Box(X, Y, Width, Height);
        }
    }
}
