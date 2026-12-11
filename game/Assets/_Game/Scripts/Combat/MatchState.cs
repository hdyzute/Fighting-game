namespace GamePK.Combat
{
    public sealed class MatchState
    {
        public const int UnitsPerMeter = 1000;
        public const int InitialPlayer1X = -2000;
        public const int InitialPlayer2X = 2000;

        public int Tick { get; set; }
        public int Player1X { get; set; }
        public int Player2X { get; set; }

        public MatchState()
        {
            Tick = 0;
            Player1X = InitialPlayer1X;
            Player2X = InitialPlayer2X;
        }
    }
}
