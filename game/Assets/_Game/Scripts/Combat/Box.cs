namespace GamePK.Combat
{
    public readonly struct Box
    {
        public int X { get; }
        public int Y { get; }
        public int Width { get; }
        public int Height { get; }

        public int Left => X - (Width / 2);
        public int Right => Left + Width;
        public int Bottom => Y;
        public int Top => Y + Height;

        public Box(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public Box ToWorld(int originX, int originY, bool facingRight)
        {
            int worldX = facingRight ? originX + X : originX - X;
            int worldY = originY + Y;
            return new Box(worldX, worldY, Width, Height);
        }

        public bool Overlaps(Box other)
        {
            return Left < other.Right &&
                   Right > other.Left &&
                   Bottom < other.Top &&
                   Top > other.Bottom;
        }

        public bool TryGetIntersectionCenter(Box other, out int centerX, out int centerY)
        {
            int left = Left > other.Left ? Left : other.Left;
            int right = Right < other.Right ? Right : other.Right;
            int bottom = Bottom > other.Bottom ? Bottom : other.Bottom;
            int top = Top < other.Top ? Top : other.Top;

            if (left >= right || bottom >= top)
            {
                centerX = 0;
                centerY = 0;
                return false;
            }

            centerX = (left + right) / 2;
            centerY = (bottom + top) / 2;
            return true;
        }
    }
}
