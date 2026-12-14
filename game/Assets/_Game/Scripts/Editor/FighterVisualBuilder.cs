using System;
using System.Collections.Generic;
using GamePK.Runtime;
using UniVRM10;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    public static class FighterVisualBuilder
    {
        public const string ProfilesFolder = "Assets/_Game/Data/Characters";
        public const string DefaultP1ProfilePath = ProfilesFolder + "/YBot_P1.asset";
        public const string DefaultP2ProfilePath = ProfilesFolder + "/YBot_P2.asset";
        public const string LangSuongProfilePath = ProfilesFolder + "/LangSuong.asset";
        public const string LangSuongVrmPath = "Assets/_Game/Art/Characters/LangSuong/LangSuong.vrm";
        public const string LangSuongMaterialsFolder = "Assets/_Game/Art/Characters/LangSuong/Materials";
        public const float LangSuongTargetHeightMeters = 1.70f;

        private const string MaterialsFolder = "Assets/_Game/Art/Materials";
        private const string P1CelBodyMatPath = MaterialsFolder + "/P1CelBody.mat";
        private const string P1CelJointsMatPath = MaterialsFolder + "/P1CelJoints.mat";
        private const string P2CelBodyMatPath = MaterialsFolder + "/P2CelBody.mat";
        private const string P2CelJointsMatPath = MaterialsFolder + "/P2CelJoints.mat";

        private static readonly Vector3 LangSuongSwordOffset = new Vector3(0.08f, 0.02f, 0.015f);
        private static readonly Vector3 LangSuongSwordEuler = new Vector3(0f, 90f, 0f);

        [MenuItem("GamePK/Build Visual Profiles")]
        public static void BuildDefaultProfiles()
        {
            AnimationBindingBuilder.Build();
            EnsureDefaultProfiles(out _, out _);
            EnsureLangSuongProfile();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FighterVisualBuilder] Ensured YBot_P1, YBot_P2, and LangSuong visual profiles.");
        }

        public static void EnsureDefaultProfiles(
            out FighterVisualProfile p1Profile,
            out FighterVisualProfile p2Profile)
        {
            ArenaAssetWiring.EnsureFolderExists(ProfilesFolder);
            ArenaAssetWiring.EnsureFolderExists(MaterialsFolder);

            GameObject yBotPrefab = ArenaAssetWiring.RequireAsset<GameObject>(MixamoImportPostprocessor.YBotAssetPath);
            FighterAnimationSet animationSet = ArenaAssetWiring.RequireAsset<FighterAnimationSet>(AnimationBindingBuilder.AnimationSetAssetPath);

            // Vật liệu cel-shaded + viền đen: P1 trắng ngà điểm xanh băng, P2 cam đỏ.
            Material p1CelBody = ArenaEnvironmentBuilder.CreateCelMaterial(
                P1CelBodyMatPath,
                baseColor: new Color(0.96f, 0.95f, 0.92f, 1f),
                shadowColor: new Color(0.54f, 0.62f, 0.76f, 1f),
                accentColor: new Color(0.38f, 0.80f, 0.98f, 1f),
                rimColor: new Color(0.62f, 0.90f, 1.0f, 1f),
                outlineWidth: 0.0055f,
                accentAmount: 0.20f);
            Material p1CelJoints = ArenaEnvironmentBuilder.CreateCelMaterial(
                P1CelJointsMatPath,
                baseColor: new Color(0.32f, 0.72f, 0.92f, 1f),
                shadowColor: new Color(0.16f, 0.34f, 0.56f, 1f),
                accentColor: new Color(0.60f, 0.90f, 1.0f, 1f),
                rimColor: new Color(0.75f, 0.95f, 1.0f, 1f),
                outlineWidth: 0.0050f,
                accentAmount: 0.25f);
            Material p2CelBody = ArenaEnvironmentBuilder.CreateCelMaterial(
                P2CelBodyMatPath,
                baseColor: new Color(0.95f, 0.40f, 0.16f, 1f),
                shadowColor: new Color(0.56f, 0.18f, 0.12f, 1f),
                accentColor: new Color(1.0f, 0.66f, 0.24f, 1f),
                rimColor: new Color(0.98f, 0.78f, 0.55f, 1f),
                outlineWidth: 0.0055f,
                accentAmount: 0.22f);
            Material p2CelJoints = ArenaEnvironmentBuilder.CreateCelMaterial(
                P2CelJointsMatPath,
                baseColor: new Color(0.32f, 0.14f, 0.16f, 1f),
                shadowColor: new Color(0.18f, 0.08f, 0.10f, 1f),
                accentColor: new Color(0.82f, 0.28f, 0.16f, 1f),
                rimColor: new Color(0.90f, 0.55f, 0.40f, 1f),
                outlineWidth: 0.0050f,
                accentAmount: 0.20f);

            p1Profile = LoadOrCreateProfile(DefaultP1ProfilePath, yBotPrefab, animationSet, 1f, p1CelBody, p1CelJoints);
            p2Profile = LoadOrCreateProfile(DefaultP2ProfilePath, yBotPrefab, animationSet, 1f, p2CelBody, p2CelJoints);
        }

        public static FighterVisualProfile EnsureLangSuongProfile()
        {
            ArenaAssetWiring.EnsureFolderExists(ProfilesFolder);

            GameObject vrmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LangSuongVrmPath);
            if (vrmPrefab == null)
            {
                AssetDatabase.ImportAsset(LangSuongVrmPath, ImportAssetOptions.ForceUpdate);
                vrmPrefab = ArenaAssetWiring.RequireAsset<GameObject>(LangSuongVrmPath);
            }
            FighterAnimationSet animationSet = LangSuongAnimationBuilder.Build();
            FighterMaterialOverride[] overrides = VrmMaterialConverter.ConvertPrefabMaterials(vrmPrefab, LangSuongMaterialsFolder);

            float rawHeight = MeasurePrefabHeight(vrmPrefab);
            float scale = rawHeight > 0.1f ? LangSuongTargetHeightMeters / rawHeight : 1f;

            FighterVisualProfile profile = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(LangSuongProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<FighterVisualProfile>();
                AssetDatabase.CreateAsset(profile, LangSuongProfilePath);
            }

            profile.Configure(vrmPrefab, animationSet, scale, null, null);
            profile.ConfigureCharacterVisuals(
                LangSuongTargetHeightMeters,
                scale,
                LangSuongSwordOffset,
                LangSuongSwordEuler,
                springBones: true,
                overrides,
                yawOffsetDeg: 0f,
                jianSword: true,
                swordFinger: true);
            EditorUtility.SetDirty(profile);
            LangSuongAnimationBuilder.ApplyMeasuredImpactTimes(profile);
            return profile;
        }

        public static float MeasurePrefabHeight(GameObject prefab)
        {
            if (prefab == null)
            {
                return 0f;
            }

            GameObject temp = PrefabUtility.IsPartOfPrefabAsset(prefab)
                ? (GameObject)PrefabUtility.InstantiatePrefab(prefab)
                : UnityEngine.Object.Instantiate(prefab);
            if (temp == null)
            {
                return 0f;
            }

            try
            {
                temp.hideFlags = HideFlags.HideAndDontSave;
                temp.transform.position = Vector3.zero;
                temp.transform.rotation = Quaternion.identity;
                temp.transform.localScale = Vector3.one;
                return MeasureInstanceHeight(temp);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        public static float MeasureInstanceHeight(GameObject instance)
        {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            bool hasBounds = false;
            Bounds combined = default;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                {
                    continue;
                }

                Bounds b = r.bounds;
                if (b.size.sqrMagnitude < 1e-6f)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    combined = b;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(b);
                }
            }

            return hasBounds ? combined.size.y : 0f;
        }

        public static FighterVisualProfile LoadDefaultP1Profile()
        {
            EnsureDefaultProfiles(out FighterVisualProfile p1, out _);
            return p1;
        }

        public static FighterVisualProfile LoadDefaultP2Profile()
        {
            EnsureDefaultProfiles(out _, out FighterVisualProfile p2);
            return p2;
        }

        public static FighterVisualProfile LoadOrCreateProfile(
            string assetPath,
            GameObject defaultModel,
            FighterAnimationSet defaultAnimSet,
            float defaultScale,
            Material defaultBodyMaterial,
            Material defaultJointsMaterial)
        {
            // Nếu hồ sơ đã tồn tại thì giữ nguyên mọi lựa chọn đã chỉnh, không tạo bản trùng và không ghi đè.
            FighterVisualProfile existing = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            FighterVisualProfile created = ScriptableObject.CreateInstance<FighterVisualProfile>();
            created.Configure(defaultModel, defaultAnimSet, defaultScale, defaultBodyMaterial, defaultJointsMaterial);
            AssetDatabase.CreateAsset(created, assetPath);
            EditorUtility.SetDirty(created);
            return created;
        }

        public static void ValidateProfileOrThrow(FighterVisualProfile profile, string sideLabel)
        {
            string side = string.IsNullOrEmpty(sideLabel) ? "Fighter" : sideLabel;
            if (profile == null)
            {
                throw new InvalidOperationException($"[FighterVisualBuilder] {side}: FighterVisualProfile is null.");
            }

            if (!profile.Validate(side, out string error))
            {
                throw new InvalidOperationException($"[FighterVisualBuilder] {error}");
            }
        }

        public static CharacterAnimatorDriver CreateFighterModel(
            string name,
            string sideLabel,
            Vector3 position,
            float yawDeg,
            FighterVisualProfile profile)
        {
            ValidateProfileOrThrow(profile, sideLabel);

            GameObject modelGo = PrefabUtility.IsPartOfPrefabAsset(profile.ModelPrefab)
                ? (GameObject)PrefabUtility.InstantiatePrefab(profile.ModelPrefab)
                : UnityEngine.Object.Instantiate(profile.ModelPrefab);

            if (modelGo == null)
            {
                throw new InvalidOperationException($"[FighterVisualBuilder] {sideLabel}: failed to instantiate ModelPrefab '{profile.ModelPrefab.name}'.");
            }

            modelGo.name = name;
            modelGo.transform.position = position;
            modelGo.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            modelGo.transform.localScale = Vector3.one * profile.DisplayScale;

            Animator animator = modelGo.GetComponentInChildren<Animator>(true);
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            {
                UnityEngine.Object.DestroyImmediate(modelGo);
                throw new InvalidOperationException($"[FighterVisualBuilder] {sideLabel}: '{name}' has missing Animator or non-Humanoid Avatar.");
            }

            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            SkinnedMeshRenderer[] skinnedRenderers = modelGo.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinnedRenderers.Length; i++)
            {
                skinnedRenderers[i].motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }

            if (profile.MaterialOverrides != null && profile.MaterialOverrides.Length > 0)
            {
                ApplyMaterialOverrides(modelGo, profile.MaterialOverrides);
            }
            else
            {
                AssignCelMaterialsToModel(modelGo, profile.BodyMaterial, profile.JointsMaterial);
            }

            Vrm10Instance vrmInstance = modelGo.GetComponentInChildren<Vrm10Instance>(true);
            if (vrmInstance != null)
            {
                vrmInstance.UpdateType = Vrm10Instance.UpdateTypes.None;
                VrmSpringBoneController springCtrl = modelGo.AddComponent<VrmSpringBoneController>();
                springCtrl.Configure(profile.EnableSpringBones);
            }

            if (profile.EnableSwordFinger)
            {
                SwordFingerController fingerCtrl = modelGo.AddComponent<SwordFingerController>();
                fingerCtrl.Configure(true);
            }

            CharacterAnimatorDriver driver = modelGo.AddComponent<CharacterAnimatorDriver>();
            SerializedObject so = new SerializedObject(driver);
            so.FindProperty("animationSet").objectReferenceValue = profile.AnimationSet;
            so.FindProperty("targetAnimator").objectReferenceValue = animator;
            so.FindProperty("swordLocalOffset").vector3Value = profile.SwordLocalOffset;
            so.FindProperty("swordLocalEulerAngles").vector3Value = profile.SwordLocalEulerAngles;
            so.FindProperty("modelYawOffsetDeg").floatValue = profile.ModelYawOffsetDeg;
            so.FindProperty("useJianSword").boolValue = profile.UseJianSword;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (so.FindProperty("animationSet").objectReferenceValue == null)
            {
                UnityEngine.Object.DestroyImmediate(modelGo);
                throw new InvalidOperationException($"[FighterVisualBuilder] {sideLabel}: failed to serialize animationSet on '{name}'.");
            }

            return driver;
        }

        private static void ApplyMaterialOverrides(GameObject modelGo, FighterMaterialOverride[] overrides)
        {
            Dictionary<string, Material> map = new Dictionary<string, Material>(overrides.Length, StringComparer.Ordinal);
            for (int i = 0; i < overrides.Length; i++)
            {
                if (!string.IsNullOrEmpty(overrides[i].sourceMaterialName) && overrides[i].targetMaterial != null)
                {
                    map[overrides[i].sourceMaterialName] = overrides[i].targetMaterial;
                }
            }

            Renderer[] renderers = modelGo.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                {
                    continue;
                }

                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material src = mats[m];
                    if (src == null)
                    {
                        continue;
                    }

                    string cleanName = VrmMaterialConverter.CleanMaterialName(src.name);
                    if (map.TryGetValue(cleanName, out Material replacement))
                    {
                        mats[m] = replacement;
                        changed = true;
                    }
                }

                if (changed)
                {
                    r.sharedMaterials = mats;
                }
            }
        }

        private static void AssignCelMaterialsToModel(GameObject modelGo, Material bodyMaterial, Material jointsMaterial)
        {
            Renderer[] renderers = modelGo.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                {
                    continue;
                }

                bool isJoints = r.name.IndexOf("Joints", StringComparison.OrdinalIgnoreCase) >= 0;
                Material targetMat = isJoints && jointsMaterial != null ? jointsMaterial : bodyMaterial;
                if (targetMat == null)
                {
                    continue;
                }

                int count = Mathf.Max(1, r.sharedMaterials.Length);
                Material[] mats = new Material[count];
                for (int m = 0; m < count; m++)
                {
                    mats[m] = targetMat;
                }

                r.sharedMaterials = mats;
            }
        }
    }
}
