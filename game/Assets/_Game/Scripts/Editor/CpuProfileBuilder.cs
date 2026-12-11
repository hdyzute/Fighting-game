using System.IO;
using GamePK.Combat;
using GamePK.Runtime;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    public static class CpuProfileBuilder
    {
        public const string CpuFolder = "Assets/_Game/Data/Cpu";
        public const string EasyAssetPath = CpuFolder + "/CpuEasy.asset";
        public const string NormalAssetPath = CpuFolder + "/CpuNormal.asset";
        public const string HardAssetPath = CpuFolder + "/CpuHard.asset";

        [MenuItem("GamePK/Build CPU Profiles")]
        public static void Build()
        {
            EnsureFolderExists(CpuFolder);

            bool dirty = false;
            dirty |= CreateIfMissing(EasyAssetPath, CpuProfile.Easy);
            dirty |= CreateIfMissing(NormalAssetPath, CpuProfile.Normal);
            dirty |= CreateIfMissing(HardAssetPath, CpuProfile.Hard);

            if (dirty)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log("[CpuProfileBuilder] Completed (existing files preserved).");
        }

        private static bool CreateIfMissing(string assetPath, CpuProfile preset)
        {
            CpuProfileAsset existing = AssetDatabase.LoadAssetAtPath<CpuProfileAsset>(assetPath);
            if (existing != null || File.Exists(assetPath))
            {
                Debug.Log($"[CpuProfileBuilder] Skipped existing asset: {assetPath}");
                return false;
            }

            CpuProfileAsset asset = ScriptableObject.CreateInstance<CpuProfileAsset>();
            asset.Difficulty = preset.Difficulty;
            asset.ReactionTicks = preset.ReactionTicks;
            asset.BlockChance = preset.BlockChance;
            asset.GuessChance = preset.GuessChance;
            asset.AntiAirChance = preset.AntiAirChance;
            asset.PunishChance = preset.PunishChance;
            asset.TechChance = preset.TechChance;
            asset.ComboDepth = preset.ComboDepth;

            AssetDatabase.CreateAsset(asset, assetPath);
            Debug.Log($"[CpuProfileBuilder] Created {assetPath}");
            return true;
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath))
            {
                return;
            }

            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
