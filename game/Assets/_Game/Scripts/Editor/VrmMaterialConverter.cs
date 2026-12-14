using System;
using System.Collections.Generic;
using System.Text;
using GamePK.Runtime;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    public static class VrmMaterialConverter
    {
        public const string TexturedCelShaderName = "GamePK/CelCharacterTextured";

        private static readonly string[] FaceOrEyeKeywords =
        {
            "Face", "Eye", "Brow", "Lash", "Mouth", "Iris", "Highlight", "Eyeline", "Eyelash"
        };

        public static bool IsFaceOrEyeMaterialName(string materialName)
        {
            if (string.IsNullOrEmpty(materialName))
            {
                return false;
            }

            for (int i = 0; i < FaceOrEyeKeywords.Length; i++)
            {
                if (materialName.IndexOf(FaceOrEyeKeywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        public static FighterMaterialOverride[] ConvertPrefabMaterials(GameObject vrmPrefab, string materialsFolder)
        {
            if (vrmPrefab == null)
            {
                throw new InvalidOperationException("[VrmMaterialConverter] VRM prefab is null.");
            }

            Shader shader = Shader.Find(TexturedCelShaderName);
            if (shader == null)
            {
                throw new InvalidOperationException($"[VrmMaterialConverter] Shader '{TexturedCelShaderName}' not found.");
            }

            ArenaAssetWiring.EnsureFolderExists(materialsFolder);

            Renderer[] renderers = vrmPrefab.GetComponentsInChildren<Renderer>(true);
            List<FighterMaterialOverride> overrides = new List<FighterMaterialOverride>();
            HashSet<string> seenNames = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                {
                    continue;
                }

                Material[] mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material src = mats[m];
                    if (src == null)
                    {
                        continue;
                    }

                    string cleanName = CleanMaterialName(src.name);
                    if (!seenNames.Add(cleanName))
                    {
                        continue;
                    }

                    Material converted = CreateOrUpdateMaterial(src, cleanName, materialsFolder, shader);
                    overrides.Add(new FighterMaterialOverride(cleanName, converted));
                }
            }

            return overrides.ToArray();
        }

        public static string CleanMaterialName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
            {
                return "Unnamed";
            }

            const string instanceSuffix = " (Instance)";
            return rawName.EndsWith(instanceSuffix, StringComparison.Ordinal)
                ? rawName.Substring(0, rawName.Length - instanceSuffix.Length)
                : rawName;
        }

        private static Material CreateOrUpdateMaterial(
            Material src,
            string cleanName,
            string materialsFolder,
            Shader celShader)
        {
            string fileName = SanitizeFileName(cleanName) + ".mat";
            string assetPath = materialsFolder.TrimEnd('/') + "/" + fileName;

            Material dst = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (dst == null)
            {
                dst = new Material(celShader);
                AssetDatabase.CreateAsset(dst, assetPath);
            }
            else if (dst.shader != celShader)
            {
                dst.shader = celShader;
            }

            Texture baseTex = ReadTexture(src, "_MainTex", "_BaseMap");
            Color baseColor = ReadColor(src, "_Color", "_BaseColor", Color.white);
            Texture shadeTex = ReadTexture(src, "_ShadeTex", "_ShadeTexture");
            Color shadeColor = ReadColor(src, "_ShadeColor", "_ShadeColor", new Color(0.78f, 0.80f, 0.88f, 1f));

            bool isFaceOrEye = IsFaceOrEyeMaterialName(cleanName);
            bool isHair = cleanName.IndexOf("Hair", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isBodySkin = !isFaceOrEye && cleanName.IndexOf("SKIN", StringComparison.OrdinalIgnoreCase) >= 0;

            if (shadeTex == null && shadeColor.r > 0.98f && shadeColor.g > 0.98f && shadeColor.b > 0.98f)
            {
                shadeColor = isFaceOrEye
                    ? new Color(0.92f, 0.89f, 0.92f, 1f)
                    : new Color(0.76f, 0.79f, 0.88f, 1f);
            }

            int alphaMode = src.HasProperty("_AlphaMode") ? Mathf.RoundToInt(src.GetFloat("_AlphaMode")) : 0;
            float srcCutoff = src.HasProperty("_Cutoff") ? src.GetFloat("_Cutoff") : 0.5f;
            bool useAlphaClip = alphaMode == 1 || alphaMode == 2;
            float cutoff = alphaMode == 2 ? Mathf.Min(srcCutoff, 0.25f) : srcCutoff;

            bool doubleSided = (src.HasProperty("_DoubleSided") && src.GetFloat("_DoubleSided") > 0.5f) ||
                               (src.HasProperty("_M_CullMode") && src.GetFloat("_M_CullMode") < 0.5f) ||
                               isHair;
            float cullMode = doubleSided ? 0f : 2f;

            float outlineWidth = isFaceOrEye
                ? 0f
                : isBodySkin
                    ? 0.0022f
                    : isHair
                        ? 0.0032f
                        : 0.0038f;

            float rimStrength = isFaceOrEye ? 0.08f : isBodySkin ? 0.38f : 0.78f;
            float shadowThreshold = isFaceOrEye ? -0.10f : 0.04f;

            dst.SetTexture("_BaseMap", baseTex);
            dst.SetColor("_BaseColor", baseColor);
            dst.SetTexture("_ShadeMap", shadeTex != null ? shadeTex : baseTex);
            dst.SetColor("_ShadeColor", shadeColor);
            dst.SetFloat("_UseShadeMap", shadeTex != null ? 1f : 0f);
            dst.SetColor("_RimColor", new Color(0.42f, 0.86f, 1.0f, 1f));
            dst.SetFloat("_RimStrength", rimStrength);
            dst.SetColor("_OutlineColor", new Color(0.06f, 0.06f, 0.09f, 1f));
            dst.SetFloat("_OutlineWidth", outlineWidth);
            dst.SetFloat("_ShadowThreshold", shadowThreshold);
            dst.SetFloat("_AlphaClip", useAlphaClip ? 1f : 0f);
            dst.SetFloat("_Cutoff", cutoff);
            dst.SetFloat("_Cull", cullMode);
            dst.SetColor("_FlashColor", new Color(1.35f, 1.25f, 1.15f, 1f));
            dst.SetFloat("_FlashAmount", 0f);
            dst.renderQueue = useAlphaClip ? (int)UnityEngine.Rendering.RenderQueue.AlphaTest : (int)UnityEngine.Rendering.RenderQueue.Geometry;

            // Tắt hẳn pass Outline trên 8 vật liệu mặt/mắt để GPU không dựng đỉnh vô ích; tắt ShadowCaster trên mắt/lông mi/mày.
            dst.SetShaderPassEnabled("SRPDefaultUnlit", !isFaceOrEye);
            bool isFaceOverlay = isFaceOrEye && cleanName.IndexOf("SKIN", StringComparison.OrdinalIgnoreCase) < 0;
            dst.SetShaderPassEnabled("ShadowCaster", !isFaceOverlay);

            EditorUtility.SetDirty(dst);
            return dst;
        }

        private static Texture ReadTexture(Material mat, string primaryProp, string fallbackProp)
        {
            if (mat.HasProperty(primaryProp))
            {
                Texture tex = mat.GetTexture(primaryProp);
                if (tex != null)
                {
                    return tex;
                }
            }

            if (mat.HasProperty(fallbackProp))
            {
                return mat.GetTexture(fallbackProp);
            }

            return null;
        }

        private static Color ReadColor(Material mat, string primaryProp, string fallbackProp, Color defaultValue)
        {
            if (mat.HasProperty(primaryProp))
            {
                return mat.GetColor(primaryProp);
            }

            if (mat.HasProperty(fallbackProp))
            {
                return mat.GetColor(fallbackProp);
            }

            return defaultValue;
        }

        private static string SanitizeFileName(string raw)
        {
            StringBuilder sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                bool valid = char.IsLetterOrDigit(c) || c == '_' || c == '-';
                sb.Append(valid ? c : '_');
            }

            return sb.Length > 0 ? sb.ToString() : "Material";
        }
    }
}
