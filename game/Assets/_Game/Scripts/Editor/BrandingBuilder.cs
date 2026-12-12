using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace GamePK.EditorTools
{
    public static class BrandingBuilder
    {
        public const string ProductName = "Phá Cảnh";
        public const string TitleFontTtfPath = "Assets/_Game/Art/Fonts/CormorantSC-Bold.ttf";
        public const string TitleFontAssetPath = "Assets/_Game/Art/Fonts/PhaCanhTitleFont.asset";

        [MenuItem("GamePK/Apply Pha Canh Branding")]
        public static void Apply()
        {
            PlayerSettings.productName = ProductName;

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(TitleFontTtfPath);
            if (sourceFont == null)
            {
                throw new InvalidOperationException($"Missing title font at {TitleFontTtfPath}");
            }

            FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<FontAsset>(TitleFontAssetPath);
            if (fontAsset == null)
            {
                fontAsset = FontAsset.CreateFontAsset(sourceFont);
                fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                AssetDatabase.CreateAsset(fontAsset, TitleFontAssetPath);

                if (fontAsset.atlasTexture != null)
                {
                    fontAsset.atlasTexture.name = "PhaCanhTitleFont Atlas";
                    AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
                }

                if (fontAsset.material != null)
                {
                    fontAsset.material.name = "PhaCanhTitleFont Material";
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                }
            }

            // Đảm bảo ký tự tiếng Việt có dấu (Á, Ả) luôn nằm sẵn trong atlas kể cả ở bản build.
            fontAsset.TryAddCharacters("PHÁ CẢNHphácảnhBREAKTHROUGH ", out string missing);
            if (!string.IsNullOrEmpty(missing))
            {
                Debug.LogWarning($"[BrandingBuilder] Missing glyphs in title font: {missing}");
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[BrandingBuilder] Set productName='{PlayerSettings.productName}' and updated {TitleFontAssetPath}.");
        }
    }
}
