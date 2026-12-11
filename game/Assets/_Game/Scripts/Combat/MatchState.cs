namespace GamePK.Combat
{
    public sealed class MatchState
    {
        public const int UnitsPerMeter = 1000;
        public const int InitialPlayer1X = -2000;
        public const int InitialPlayer2X = 2000;

        public int Tick { get; internal set; }
        public FighterState P1 { get; internal set; }
        public FighterState P2 { get; internal set; }

        public MatchState()
        {
            Tick = 0;
            P1 = new FighterState(InitialPlayer1X, 0, true);
            P2 = new FighterState(InitialPlayer2X, 0, false);
        }

        public MatchState Clone()
        {
            return new MatchState
            {
                Tick = Tick,
                P1 = P1,
                P2 = P2
            };
        }
    }
}
