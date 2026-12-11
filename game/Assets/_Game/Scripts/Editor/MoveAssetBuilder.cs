using System.IO;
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

            bool createdAny = false;
            createdAny |= CreateMoveIfMissing(
                LightAssetPath,
                startup: 4, active: 3, recovery: 7,
                damage: 300, hitstun: 13, hitstop: 7, pushback: 400,
                hitboxX: 350, hitboxY: 1000, hitboxWidth: 500, hitboxHeight: 300);

            createdAny |= CreateMoveIfMissing(
                MediumAssetPath,
                startup: 7, active: 3, recovery: 14,
                damage: 600, hitstun: 21, hitstop: 9, pushback: 600,
                hitboxX: 450, hitboxY: 800, hitboxWidth: 600, hitboxHeight: 400);

            createdAny |= CreateMoveIfMissing(
                HeavyAssetPath,
                startup: 11, active: 4, recovery: 20,
                damage: 900, hitstun: 25, hitstop: 11, pushback: 900,
                hitboxX: 550, hitboxY: 900, hitboxWidth: 700, hitboxHeight: 400);

            if (createdAny)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log("[MoveAssetBuilder] Completed (existing move assets preserved).");
        }

        private static bool CreateMoveIfMissing(
            string assetPath,
            int startup,
            int active,
            int recovery,
            int damage,
            int hitstun,
            int hitstop,
            int pushback,
            int hitboxX,
            int hitboxY,
            int hitboxWidth,
            int hitboxHeight)
        {
            // Không ghi đè nếu file đã tồn tại để giữ các chỉnh sửa trong Inspector.
            if (File.Exists(assetPath) || AssetDatabase.LoadAssetAtPath<MoveAsset>(assetPath) != null)
            {
                Debug.Log($"[MoveAssetBuilder] Skipped existing asset: {assetPath}");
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
