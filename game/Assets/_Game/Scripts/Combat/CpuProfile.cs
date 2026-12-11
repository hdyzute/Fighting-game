namespace GamePK.Combat
{
    public sealed class CpuProfile
    {
        public CpuDifficulty Difficulty { get; }
        public int ReactionTicks { get; }
        public int BlockChance { get; }
        public int GuessChance { get; }
        public int AntiAirChance { get; }
        public int PunishChance { get; }
        public int TechChance { get; }
        public int ComboDepth { get; }
        public int GuardChance { get; }
        public int GuardAfterBlockChance { get; }

        public CpuProfile(
            CpuDifficulty difficulty,
            int reactionTicks,
            int blockChance,
            int guessChance,
            int antiAirChance,
            int punishChance,
            int techChance,
            int comboDepth,
            int guardChance = 40,
            int guardAfterBlockChance = 50)
        {
            Difficulty = difficulty;
            ReactionTicks = reactionTicks > 0 ? reactionTicks : 1;
            BlockChance = ClampPercent(blockChance);
            GuessChance = ClampPercent(guessChance);
            AntiAirChance = ClampPercent(antiAirChance);
            PunishChance = ClampPercent(punishChance);
            TechChance = ClampPercent(techChance);
            ComboDepth = comboDepth > 0 ? comboDepth : 1;
            GuardChance = ClampPercent(guardChance);
            GuardAfterBlockChance = ClampPercent(guardAfterBlockChance);
        }

        public static CpuProfile Easy { get; } = new CpuProfile(
            difficulty: CpuDifficulty.Easy,
            reactionTicks: 24,
            blockChance: 30,
            guessChance: 50,
            antiAirChance: 10,
            punishChance: 10,
            techChance: 10,
            comboDepth: 1,
            guardChance: 15,
            guardAfterBlockChance: 20);

        public static CpuProfile Normal { get; } = new CpuProfile(
            difficulty: CpuDifficulty.Normal,
            reactionTicks: 15,
            blockChance: 60,
            guessChance: 70,
            antiAirChance: 40,
            punishChance: 50,
            techChance: 35,
            comboDepth: 3,
            guardChance: 40,
            guardAfterBlockChance: 50);

        public static CpuProfile Hard { get; } = new CpuProfile(
            difficulty: CpuDifficulty.Hard,
            reactionTicks: 9,
            blockChance: 85,
            guessChance: 90,
            antiAirChance: 75,
            punishChance: 85,
            techChance: 60,
            comboDepth: 4,
            guardChance: 65,
            guardAfterBlockChance: 80);

        private static int ClampPercent(int value)
        {
            if (value < 0)
            {
                return 0;
            }

            if (value > 100)
            {
                return 100;
            }

            return value;
        }
    }
}
