using System;

namespace GamePK.Combat
{
    [Flags]
    public enum InputButtons : ushort
    {
        None = 0,
        Up = 1 << 0,
        Down = 1 << 1,
        Left = 1 << 2,
        Right = 1 << 3,
        Light = 1 << 4,
        Medium = 1 << 5,
        Heavy = 1 << 6,
        Special = 1 << 7,
        Super = 1 << 8
    }
}
