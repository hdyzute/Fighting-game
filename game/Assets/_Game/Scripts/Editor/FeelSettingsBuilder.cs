using System.IO;
using GamePK.Runtime;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    public static class FeelSettingsBuilder
    {
        public const string DataFolder = "Assets/_Game/Data";
        public const string FeelSettingsAssetPath = DataFolder + "/FeelSettings.asset";

        [MenuItem("GamePK/Build Feel Settings")]
        public static void Build()
        {
            EnsureFolderExists(DataFolder);

            FeelSettings existing = AssetDatabase.LoadAssetAtPath<FeelSettings>(FeelSettingsAssetPath);
            if (existing != null)
            {
                // Chỉ điền các trường đỡ đòn mới nếu asset cũ chưa có; không ghi đè trường cũ.
                if (existing.BlockSparkRatio <= 0f && existing.BlockShakeRatio <= 0f)
                {
                    existing.BlockSparkRatio = 0.6f;
                    existing.BlockShakeRatio = 0.5f;
                    existing.BlockShieldWidth = 0.25f;
                    existing.BlockShieldHeight = 1.25f;
                    EditorUtility.SetDirty(existing);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    Debug.Log($"[FeelSettingsBuilder] Populated block feel fields on existing asset: {FeelSettingsAssetPath}");
                    return;
                }

                Debug.Log($"[FeelSettingsBuilder] Skipped existing asset: {FeelSettingsAssetPath}");
                return;
            }

            if (File.Exists(FeelSettingsAssetPath))
            {
                Debug.Log($"[FeelSettingsBuilder] Skipped existing file: {FeelSettingsAssetPath}");
                return;
            }

            FeelSettings asset = ScriptableObject.CreateInstance<FeelSettings>();
            asset.BlockSparkRatio = 0.6f;
            asset.BlockShakeRatio = 0.5f;
            asset.BlockShieldWidth = 0.25f;
            asset.BlockShieldHeight = 1.25f;
            AssetDatabase.CreateAsset(asset, FeelSettingsAssetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[FeelSettingsBuilder] Created {FeelSettingsAssetPath}");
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
