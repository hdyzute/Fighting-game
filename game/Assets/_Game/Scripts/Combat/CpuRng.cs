namespace GamePK.Combat
{
    internal struct CpuRng
    {
        private const uint DefaultSeed = 0x6D2B79F5u;

        public uint State;

        public CpuRng(uint seed)
        {
            State = seed == 0u ? DefaultSeed : seed;
        }

        public bool RollPercent(int chance)
        {
            if (chance <= 0)
            {
                return false;
            }

            if (chance >= 100)
            {
                return true;
            }

            return NextRange(100) < chance;
        }

        public int NextRange(int exclusiveMax)
        {
            uint val = Next();
            return (int)(val % (uint)exclusiveMax);
        }

        public uint Next()
        {
            uint x = State == 0u ? DefaultSeed : State;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            State = x;
            return x;
        }
    }
}
