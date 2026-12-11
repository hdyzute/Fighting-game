namespace GamePK.Combat
{
    public sealed class Match
    {
        public MatchState State { get; }

        public Match()
        {
            State = new MatchState();
        }

        public void Tick(FrameInput p1, FrameInput p2)
        {
            State.Tick++;
        }
    }
}
