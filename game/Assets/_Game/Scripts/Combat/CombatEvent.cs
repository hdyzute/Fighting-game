namespace GamePK.Combat
{
    public readonly struct CombatEvent
    {
        public CombatEventType Type { get; }
        public int Player { get; }
        public int Target { get; }
        public AttackStrength Strength { get; }
        public int X { get; }
        public int Y { get; }
        public int Tick { get; }
        public int RoundNumber { get; }

        public CombatEvent(
            CombatEventType type,
            int player,
            int target,
            AttackStrength strength,
            int x,
            int y,
            int tick,
            int roundNumber = 0)
        {
            Type = type;
            Player = player;
            Target = target;
            Strength = strength;
            X = x;
            Y = y;
            Tick = tick;
            RoundNumber = roundNumber;
        }
    }
}
