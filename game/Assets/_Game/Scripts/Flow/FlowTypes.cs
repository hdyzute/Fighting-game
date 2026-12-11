namespace GamePK.Flow
{
    public readonly struct FlowMatchConfig
    {
        public bool IsTraining { get; }
        public FlowOpponentKind Opponent { get; }

        public bool IsVersusCpu =>
            !IsTraining &&
            (Opponent == FlowOpponentKind.CpuEasy ||
             Opponent == FlowOpponentKind.CpuNormal ||
             Opponent == FlowOpponentKind.CpuHard);

        public FlowMatchConfig(bool isTraining, FlowOpponentKind opponent)
        {
            IsTraining = isTraining;
            Opponent = opponent;
        }
    }

    public readonly struct FlowResultData
    {
        public FlowMatchWinner Winner { get; }
        public int P1Rounds { get; }
        public int P2Rounds { get; }
        public string Headline { get; }
        public string ScoreText { get; }

        public FlowResultData(
            FlowMatchWinner winner,
            int p1Rounds,
            int p2Rounds,
            bool isVersusCpu)
        {
            Winner = winner;
            P1Rounds = p1Rounds;
            P2Rounds = p2Rounds;
            ScoreText = $"ROUNDS  {p1Rounds} - {p2Rounds}";

            if (winner == FlowMatchWinner.Draw)
            {
                Headline = "DRAW";
            }
            else if (isVersusCpu)
            {
                Headline = winner == FlowMatchWinner.Player1 ? "YOU WIN" : "YOU LOSE";
            }
            else
            {
                Headline = winner == FlowMatchWinner.Player1 ? "PLAYER 1 WINS" : "PLAYER 2 WINS";
            }
        }
    }

    public readonly struct FlowAction
    {
        public FlowActionKind Kind { get; }
        public FlowMenuSound Sound { get; }
        public FlowMatchConfig MatchConfig { get; }

        public FlowAction(
            FlowActionKind kind,
            FlowMenuSound sound = FlowMenuSound.None,
            FlowMatchConfig matchConfig = default)
        {
            Kind = kind;
            Sound = sound;
            MatchConfig = matchConfig;
        }
    }
}
