namespace GamePK.Combat
{
    public sealed class MatchRules
    {
        public int RoundsToWin { get; }
        public int RoundTimeTicks { get; }
        public int IntroTicks { get; }
        public int RoundEndTicks { get; }
        public int RematchDelayTicks { get; }
        public bool IsTraining => RoundTimeTicks <= 0 && RoundEndTicks <= 0;

        public MatchRules(
            int roundsToWin,
            int roundTimeTicks,
            int introTicks,
            int roundEndTicks,
            int rematchDelayTicks)
        {
            RoundsToWin = roundsToWin > 0 ? roundsToWin : 1;
            RoundTimeTicks = roundTimeTicks > 0 ? roundTimeTicks : 0;
            IntroTicks = introTicks > 0 ? introTicks : 0;
            RoundEndTicks = roundEndTicks > 0 ? roundEndTicks : 0;
            RematchDelayTicks = rematchDelayTicks > 0 ? rematchDelayTicks : 0;
        }

        public static MatchRules Versus { get; } = new MatchRules(
            roundsToWin: 2,
            roundTimeTicks: 5940,
            introTicks: 90,
            roundEndTicks: 120,
            rematchDelayTicks: 60);

        public static MatchRules Training { get; } = new MatchRules(
            roundsToWin: 1,
            roundTimeTicks: 0,
            introTicks: 0,
            roundEndTicks: 0,
            rematchDelayTicks: 0);
    }
}
