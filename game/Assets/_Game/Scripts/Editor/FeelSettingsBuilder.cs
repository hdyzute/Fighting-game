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

            if (File.Exists(FeelSettingsAssetPath) || AssetDatabase.LoadAssetAtPath<FeelSettings>(FeelSettingsAssetPath) != null)
            {
                Debug.Log($"[FeelSettingsBuilder] Skipped existing asset: {FeelSettingsAssetPath}");
                return;
            }

            FeelSettings asset = ScriptableObject.CreateInstance<FeelSettings>();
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
