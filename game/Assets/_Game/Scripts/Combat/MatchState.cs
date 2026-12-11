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
        public InputHistory P1InputHistory { get; internal set; }
        public InputHistory P2InputHistory { get; internal set; }
        public int HitstopTicks { get; internal set; }
        public int SuperFreezeTicks { get; internal set; }
        public int SuperFreezeCaster { get; internal set; }
        public ProjectileState P1Projectile { get; internal set; }
        public ProjectileState P2Projectile { get; internal set; }
        public MatchPhase Phase { get; internal set; }
        public int RoundNumber { get; internal set; }
        public int P1RoundWins { get; internal set; }
        public int P2RoundWins { get; internal set; }
        public int TimerTicks { get; internal set; }
        public int PhaseTick { get; internal set; }
        public bool IsRoundOver { get; internal set; }
        public MatchWinner RoundWinner { get; internal set; }
        public MatchWinner MatchWinner { get; internal set; }
        public int TrainingFreeTicks { get; internal set; }

        public MatchState()
        {
            Tick = 0;
            P1 = new FighterState(InitialPlayer1X, 0, true);
            P2 = new FighterState(InitialPlayer2X, 0, false);
            P1InputHistory = new InputHistory();
            P2InputHistory = new InputHistory();
            HitstopTicks = 0;
            SuperFreezeTicks = 0;
            SuperFreezeCaster = 0;
            P1Projectile = default;
            P2Projectile = default;
            Phase = MatchPhase.Fighting;
            RoundNumber = 1;
            P1RoundWins = 0;
            P2RoundWins = 0;
            TimerTicks = 0;
            PhaseTick = 0;
            IsRoundOver = false;
            RoundWinner = MatchWinner.None;
            MatchWinner = MatchWinner.None;
            TrainingFreeTicks = 0;
        }

        public MatchState Clone()
        {
            return new MatchState
            {
                Tick = Tick,
                P1 = P1,
                P2 = P2,
                P1InputHistory = P1InputHistory.Clone(),
                P2InputHistory = P2InputHistory.Clone(),
                HitstopTicks = HitstopTicks,
                SuperFreezeTicks = SuperFreezeTicks,
                SuperFreezeCaster = SuperFreezeCaster,
                P1Projectile = P1Projectile,
                P2Projectile = P2Projectile,
                Phase = Phase,
                RoundNumber = RoundNumber,
                P1RoundWins = P1RoundWins,
                P2RoundWins = P2RoundWins,
                TimerTicks = TimerTicks,
                PhaseTick = PhaseTick,
                IsRoundOver = IsRoundOver,
                RoundWinner = RoundWinner,
                MatchWinner = MatchWinner,
                TrainingFreeTicks = TrainingFreeTicks
            };
        }
    }
}
