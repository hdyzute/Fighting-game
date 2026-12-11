using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    [CreateAssetMenu(fileName = "CpuProfile", menuName = "GamePK/CPU Profile")]
    public sealed class CpuProfileAsset : ScriptableObject
    {
        public CpuDifficulty Difficulty = CpuDifficulty.Normal;
        public int ReactionTicks = 15;
        [Range(0, 100)] public int BlockChance = 60;
        [Range(0, 100)] public int GuessChance = 70;
        [Range(0, 100)] public int AntiAirChance = 40;
        [Range(0, 100)] public int PunishChance = 50;
        [Range(0, 100)] public int TechChance = 35;
        public int ComboDepth = 3;
        [Range(0, 100)] public int GuardChance = 40;
        [Range(0, 100)] public int GuardAfterBlockChance = 50;

        public CpuProfile ToProfileData()
        {
            return new CpuProfile(
                Difficulty,
                ReactionTicks,
                BlockChance,
                GuessChance,
                AntiAirChance,
                PunishChance,
                TechChance,
                ComboDepth,
                GuardChance,
                GuardAfterBlockChance);
        }
    }
}
