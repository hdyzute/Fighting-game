using System.IO;
using GamePK.Combat;
using GamePK.Runtime;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    public static class MoveAssetBuilder
    {
        public const string MovesFolder = "Assets/_Game/Data/Moves";
        public const string LightAssetPath = MovesFolder + "/Light.asset";
        public const string MediumAssetPath = MovesFolder + "/Medium.asset";
        public const string HeavyAssetPath = MovesFolder + "/Heavy.asset";

        [MenuItem("GamePK/Build Move Assets")]
        public static void Build()
        {
            EnsureFolderExists(MovesFolder);

            bool dirty = false;
            dirty |= CreateOrMigrateMove(
                LightAssetPath,
                startup: 4, active: 3, recovery: 7,
                damage: 300, hitstun: 13, hitstop: 7, pushback: 400,
                hitLevel: HitLevel.Mid, blockstun: 10, blockHitstop: 5, blockPushback: 500,
                hitboxX: 350, hitboxY: 1000, hitboxWidth: 500, hitboxHeight: 300);

            dirty |= CreateOrMigrateMove(
                MediumAssetPath,
                startup: 7, active: 3, recovery: 14,
                damage: 600, hitstun: 21, hitstop: 9, pushback: 600,
                hitLevel: HitLevel.Mid, blockstun: 14, blockHitstop: 7, blockPushback: 700,
                hitboxX: 450, hitboxY: 800, hitboxWidth: 600, hitboxHeight: 400);

            dirty |= CreateOrMigrateMove(
                HeavyAssetPath,
                startup: 11, active: 4, recovery: 20,
                damage: 900, hitstun: 25, hitstop: 11, pushback: 900,
                hitLevel: HitLevel.Mid, blockstun: 17, blockHitstop: 9, blockPushback: 1000,
                hitboxX: 550, hitboxY: 900, hitboxWidth: 700, hitboxHeight: 400);

            if (dirty)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log("[MoveAssetBuilder] Completed (existing fields preserved).");
        }

        private static bool CreateOrMigrateMove(
            string assetPath,
            int startup,
            int active,
            int recovery,
            int damage,
            int hitstun,
            int hitstop,
            int pushback,
            HitLevel hitLevel,
            int blockstun,
            int blockHitstop,
            int blockPushback,
            int hitboxX,
            int hitboxY,
            int hitboxWidth,
            int hitboxHeight)
        {
            MoveAsset existing = AssetDatabase.LoadAssetAtPath<MoveAsset>(assetPath);
            if (existing != null)
            {
                // Chỉ điền 4 trường mới nếu asset cũ chưa có dữ liệu đỡ đòn; không ghi đè trường cũ.
                if (existing.Blockstun == 0 && existing.BlockHitstop == 0 && existing.BlockPushback == 0)
                {
                    existing.HitLevel = hitLevel;
                    existing.Blockstun = blockstun;
                    existing.BlockHitstop = blockHitstop;
                    existing.BlockPushback = blockPushback;
                    EditorUtility.SetDirty(existing);
                    Debug.Log($"[MoveAssetBuilder] Populated new block fields on existing asset: {assetPath}");
                    return true;
                }

                Debug.Log($"[MoveAssetBuilder] Skipped existing asset: {assetPath}");
                return false;
            }

            if (File.Exists(assetPath))
            {
                Debug.Log($"[MoveAssetBuilder] Skipped existing file: {assetPath}");
                return false;
            }

            MoveAsset asset = ScriptableObject.CreateInstance<MoveAsset>();
            asset.Startup = startup;
            asset.Active = active;
            asset.Recovery = recovery;
            asset.Damage = damage;
            asset.Hitstun = hitstun;
            asset.Hitstop = hitstop;
            asset.Pushback = pushback;
            asset.HitLevel = hitLevel;
            asset.Blockstun = blockstun;
            asset.BlockHitstop = blockHitstop;
            asset.BlockPushback = blockPushback;
            asset.HitboxX = hitboxX;
            asset.HitboxY = hitboxY;
            asset.HitboxWidth = hitboxWidth;
            asset.HitboxHeight = hitboxHeight;

            AssetDatabase.CreateAsset(asset, assetPath);
            Debug.Log($"[MoveAssetBuilder] Created {assetPath}");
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
