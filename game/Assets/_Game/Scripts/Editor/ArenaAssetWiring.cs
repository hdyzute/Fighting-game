using System;
using GamePK.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GamePK.EditorTools
{
    internal static class ArenaAssetWiring
    {
        private const string AudioFolder = "Assets/_Game/Art/Audio";

        public static T RequireAsset<T>(string assetPath) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
            {
                throw new InvalidOperationException($"[ArenaAssetWiring] Missing required {typeof(T).Name} at '{assetPath}'.");
            }

            return asset;
        }

        public static Shader RequireShader(string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new InvalidOperationException($"Required shader '{shaderName}' could not be found.");
            }

            return shader;
        }

        public static Material LoadOrCreateMaterial(string assetPath, Shader shader)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            return mat;
        }

        public static Material CreateOrUpdateLitMaterial(string assetPath, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = LoadOrCreateMaterial(assetPath, shader);
            ApplyColor(mat, color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material CreateOrUpdateAdditiveMaterial(string assetPath)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            Material mat = LoadOrCreateMaterial(assetPath, shader);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            ApplyColor(mat, Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material CreateOrUpdateSpritesDefaultMaterial(string assetPath, Color color)
        {
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = LoadOrCreateMaterial(assetPath, shader);
            ApplyColor(mat, color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void ApplyColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }

        public static void EnsureFolderExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        public static void WireCombatAudio(CombatAudio combatAudio)
        {
            SerializedObject serializedAudio = new SerializedObject(combatAudio);
            AssignAudioClips(serializedAudio, "swingClips", new[]
            {
                AudioFolder + "/knifeSlice.ogg",
                AudioFolder + "/knifeSlice2.ogg",
                AudioFolder + "/chop.ogg"
            });
            AssignAudioClips(serializedAudio, "lightHitClips", new[]
            {
                AudioFolder + "/impactGeneric_light_000.ogg",
                AudioFolder + "/impactGeneric_light_001.ogg",
                AudioFolder + "/impactGeneric_light_002.ogg"
            });
            AssignAudioClips(serializedAudio, "mediumHitClips", new[]
            {
                AudioFolder + "/impactPunch_medium_000.ogg",
                AudioFolder + "/impactPunch_medium_001.ogg",
                AudioFolder + "/impactPunch_medium_002.ogg"
            });
            AssignAudioClips(serializedAudio, "heavyHitClips", new[]
            {
                AudioFolder + "/impactPunch_heavy_000.ogg",
                AudioFolder + "/impactPunch_heavy_001.ogg",
                AudioFolder + "/impactPunch_heavy_002.ogg"
            });
            AssignAudioClips(serializedAudio, "blockClips", new[]
            {
                AudioFolder + "/impactMetal_light_000.ogg",
                AudioFolder + "/impactMetal_light_001.ogg",
                AudioFolder + "/impactMetal_light_002.ogg"
            });
            AssignAudioClips(serializedAudio, "koClips", new[]
            {
                AudioFolder + "/impactMetal_heavy_000.ogg",
                AudioFolder + "/impactMetal_heavy_001.ogg"
            });
            AssignAudioClips(serializedAudio, "knockdownClips", new[]
            {
                AudioFolder + "/impactSoft_heavy_000.ogg",
                AudioFolder + "/impactSoft_heavy_001.ogg",
                AudioFolder + "/impactSoft_heavy_002.ogg"
            });
            AssignAudioClips(serializedAudio, "specialCastClips", new[]
            {
                AudioFolder + "/drawKnife1.ogg",
                AudioFolder + "/drawKnife2.ogg"
            });
            AssignAudioClips(serializedAudio, "superChargeClips", new[]
            {
                AudioFolder + "/impactBell_heavy_000.ogg",
                AudioFolder + "/impactBell_heavy_001.ogg"
            });
            AssignAudioClip(serializedAudio, "round1Clip", AudioFolder + "/round_1.ogg");
            AssignAudioClip(serializedAudio, "round2Clip", AudioFolder + "/round_2.ogg");
            AssignAudioClip(serializedAudio, "finalRoundClip", AudioFolder + "/final_round.ogg");
            AssignAudioClip(serializedAudio, "fightClip", AudioFolder + "/fight.ogg");
            AssignAudioClip(serializedAudio, "timeOverClip", AudioFolder + "/time.ogg");
            AssignAudioClip(serializedAudio, "winnerClip", AudioFolder + "/winner.ogg");
            AssignAudioClip(serializedAudio, "tieClip", AudioFolder + "/tie.ogg");
            serializedAudio.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void WireMatchRunnerAssets(SerializedObject serializedRunner)
        {
            AssignMoveAsset(serializedRunner, "lightMove", MoveAssetBuilder.LightAssetPath);
            AssignMoveAsset(serializedRunner, "mediumMove", MoveAssetBuilder.MediumAssetPath);
            AssignMoveAsset(serializedRunner, "heavyMove", MoveAssetBuilder.HeavyAssetPath);
            AssignMoveAsset(serializedRunner, "crouchLightMove", MoveAssetBuilder.CrouchLightAssetPath);
            AssignMoveAsset(serializedRunner, "crouchMediumMove", MoveAssetBuilder.CrouchMediumAssetPath);
            AssignMoveAsset(serializedRunner, "crouchHeavyMove", MoveAssetBuilder.CrouchHeavyAssetPath);
            AssignMoveAsset(serializedRunner, "airLightMove", MoveAssetBuilder.AirLightAssetPath);
            AssignMoveAsset(serializedRunner, "airMediumMove", MoveAssetBuilder.AirMediumAssetPath);
            AssignMoveAsset(serializedRunner, "airHeavyMove", MoveAssetBuilder.AirHeavyAssetPath);
            AssignMoveAsset(serializedRunner, "projectileMove", MoveAssetBuilder.ProjectileAssetPath);
            AssignMoveAsset(serializedRunner, "rushMove", MoveAssetBuilder.RushAssetPath);
            AssignMoveAsset(serializedRunner, "antiAirMove", MoveAssetBuilder.AntiAirAssetPath);
            AssignMoveAsset(serializedRunner, "superMove", MoveAssetBuilder.SuperAssetPath);
            serializedRunner.FindProperty("feelSettings").objectReferenceValue = RequireAsset<FeelSettings>(FeelSettingsBuilder.FeelSettingsAssetPath);
            serializedRunner.FindProperty("cpuEasyProfile").objectReferenceValue = RequireAsset<CpuProfileAsset>(CpuProfileBuilder.EasyAssetPath);
            serializedRunner.FindProperty("cpuNormalProfile").objectReferenceValue = RequireAsset<CpuProfileAsset>(CpuProfileBuilder.NormalAssetPath);
            serializedRunner.FindProperty("cpuHardProfile").objectReferenceValue = RequireAsset<CpuProfileAsset>(CpuProfileBuilder.HardAssetPath);
        }

        private static void AssignMoveAsset(SerializedObject so, string propertyName, string assetPath)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop == null)
            {
                throw new InvalidOperationException($"Missing property '{propertyName}' on MatchRunner.");
            }

            prop.objectReferenceValue = RequireAsset<MoveAsset>(assetPath);
        }

        private static void AssignAudioClip(SerializedObject so, string propertyName, string assetPath)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop == null)
            {
                throw new InvalidOperationException($"Missing audio property '{propertyName}'.");
            }

            prop.objectReferenceValue = RequireAsset<AudioClip>(assetPath);
        }

        private static void AssignAudioClips(SerializedObject so, string propertyName, string[] assetPaths)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop == null)
            {
                throw new InvalidOperationException($"Missing audio array property '{propertyName}'.");
            }

            prop.arraySize = assetPaths.Length;
            for (int i = 0; i < assetPaths.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = RequireAsset<AudioClip>(assetPaths[i]);
            }
        }
    }
}
