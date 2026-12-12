using System;
using System.IO;
using GamePK.Combat;
using GamePK.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace GamePK.EditorTools
{
    public static class ArenaSceneBuilder
    {
        private const string ScenePath = "Assets/_Game/Scenes/Arena.unity";
        private const string MaterialsFolder = "Assets/_Game/Art/Materials";
        private const string UiFolder = "Assets/_Game/UI";
        private const string PanelSettingsPath = UiFolder + "/MatchHudPanelSettings.asset";
        private const string OverlayPanelSettingsPath = UiFolder + "/ArenaOverlayPanelSettings.asset";
        private const string ThemePath = UiFolder + "/MatchHudTheme.tss";
        private const string HudUxmlPath = UiFolder + "/MatchHud.uxml";
        private const string OverlayUxmlPath = UiFolder + "/ArenaOverlay.uxml";

        private const string Fighter1CapsuleMatPath = MaterialsFolder + "/Fighter1Blue.mat";
        private const string Fighter2CapsuleMatPath = MaterialsFolder + "/Fighter2Red.mat";
        private const string P1CelBodyMatPath = MaterialsFolder + "/P1CelBody.mat";
        private const string P1CelJointsMatPath = MaterialsFolder + "/P1CelJoints.mat";
        private const string P2CelBodyMatPath = MaterialsFolder + "/P2CelBody.mat";
        private const string P2CelJointsMatPath = MaterialsFolder + "/P2CelJoints.mat";
        private const string P1SwordGlowMatPath = MaterialsFolder + "/P1IceSwordGlow.mat";
        private const string P2SwordGlowMatPath = MaterialsFolder + "/P2IceSwordGlow.mat";
        private const string SparkMaterialPath = MaterialsFolder + "/SparkAdditive.mat";
        private const string FlashRingMaterialPath = MaterialsFolder + "/FlashRingAdditive.mat";
        private const string DustMaterialPath = MaterialsFolder + "/DustPuff.mat";
        private const string SwordTrailMaterialPath = MaterialsFolder + "/SwordTrail.mat";
        private const string BlockShieldMaterialPath = MaterialsFolder + "/BlockShield.mat";

        [MenuItem("GamePK/Build Arena Scene")]
        public static void Build()
        {
            MoveAssetBuilder.Build();
            FeelSettingsBuilder.Build();
            CpuProfileBuilder.Build();
            AnimationBindingBuilder.Build();

            ArenaAssetWiring.EnsureFolderExists("Assets/_Game/Scenes");
            ArenaAssetWiring.EnsureFolderExists(MaterialsFolder);
            ArenaAssetWiring.EnsureFolderExists(UiFolder);

            // Tạo scene mới TRƯỚC khi nạp asset để Resources.UnloadUnusedAssets không gỡ mất ScriptableObject.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            PanelSettings panelSettings = CreateOrUpdatePanelSettings();
            PanelSettings overlayPanelSettings = MenuSceneBuilder.CreateOrUpdatePanelSettings(OverlayPanelSettingsPath, sortingOrder: 20);
            VisualTreeAsset hudUxml = ArenaAssetWiring.RequireAsset<VisualTreeAsset>(HudUxmlPath);
            VisualTreeAsset overlayUxml = ArenaAssetWiring.RequireAsset<VisualTreeAsset>(OverlayUxmlPath);
            FighterAnimationSet animationSet = ValidateAnimationSet();

            Material fighter1CapsuleMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(Fighter1CapsuleMatPath, new Color(0.15f, 0.45f, 0.95f));
            Material fighter2CapsuleMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(Fighter2CapsuleMatPath, new Color(0.92f, 0.22f, 0.22f));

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

            Material p1SwordGlow = ArenaEnvironmentBuilder.CreateSwordGlowMaterial(
                P1SwordGlowMatPath,
                new Color(0.55f, 1.38f, 1.85f, 1f),
                new Color(1.25f, 1.80f, 2.05f, 1f));
            Material p2SwordGlow = ArenaEnvironmentBuilder.CreateSwordGlowMaterial(
                P2SwordGlowMatPath,
                new Color(0.62f, 1.28f, 1.72f, 1f),
                new Color(1.20f, 1.72f, 1.96f, 1f));

            Material sparkMat = ArenaAssetWiring.CreateOrUpdateAdditiveMaterial(SparkMaterialPath);
            Material flashRingMat = ArenaAssetWiring.CreateOrUpdateAdditiveMaterial(FlashRingMaterialPath);
            Material dustMat = ArenaAssetWiring.CreateOrUpdateSpritesDefaultMaterial(DustMaterialPath, Color.white);
            Material swordTrailMat = ArenaAssetWiring.CreateOrUpdateSpritesDefaultMaterial(SwordTrailMaterialPath, Color.white);
            Material blockShieldMat = ArenaAssetWiring.CreateOrUpdateSpritesDefaultMaterial(BlockShieldMaterialPath, new Color(0.55f, 0.90f, 1.0f, 0.85f));

            Camera mainCamera = CreateCamera();
            ArenaEnvironmentBuilder.BuildEnvironment(mainCamera);

            float p1X = MatchState.InitialPlayer1X / (float)MatchState.UnitsPerMeter;
            float p2X = MatchState.InitialPlayer2X / (float)MatchState.UnitsPerMeter;

            GameObject fighter1 = CreateFighterCapsule("Fighter1", new Vector3(p1X, 0.9f, 0f), fighter1CapsuleMat);
            GameObject fighter2 = CreateFighterCapsule("Fighter2", new Vector3(p2X, 0.9f, 0f), fighter2CapsuleMat);
            CharacterAnimatorDriver fighter1Model = CreateFighterModel("Fighter1Model", new Vector3(p1X, 0f, 0f), 105f, animationSet, p1CelBody, p1CelJoints);
            CharacterAnimatorDriver fighter2Model = CreateFighterModel("Fighter2Model", new Vector3(p2X, 0f, 0f), -105f, animationSet, p2CelBody, p2CelJoints);
            MatchHud matchHud = CreateMatchHud(panelSettings, hudUxml);
            ArenaMenuOverlay menuOverlay = CreateArenaOverlay(overlayPanelSettings, overlayUxml);

            CreateMatchRunner(
                fighter1.transform,
                fighter2.transform,
                fighter1Model,
                fighter2Model,
                mainCamera.transform,
                matchHud,
                menuOverlay,
                sparkMat,
                flashRingMat,
                dustMat,
                swordTrailMat,
                p1SwordGlow,
                p2SwordGlow,
                blockShieldMat);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at {ScenePath}");
            }

            BuildScript.SyncEditorBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ArenaSceneBuilder] Built {ScenePath} successfully.");
        }

        private static FighterAnimationSet ValidateAnimationSet()
        {
            FighterAnimationSet set = ArenaAssetWiring.RequireAsset<FighterAnimationSet>(AnimationBindingBuilder.AnimationSetAssetPath);
            if (set.Resolve(AnimationSlot.Idle)?.Clip == null)
            {
                throw new InvalidOperationException("[ArenaSceneBuilder] YBotAnimationSet.asset is missing Idle clip.");
            }

            Avatar yBotAvatar = ArenaAssetWiring.RequireAsset<Avatar>(MixamoImportPostprocessor.YBotAssetPath);
            if (!yBotAvatar.isHuman)
            {
                throw new InvalidOperationException("[ArenaSceneBuilder] Y_Bot Avatar is not configured as Humanoid.");
            }

            return set;
        }

        private static Camera CreateCamera()
        {
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";

            Camera cam = cameraGo.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = ArenaCameraMath.DefaultFovDeg;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 260f;
            cam.clearFlags = CameraClearFlags.Skybox;

            cameraGo.AddComponent<AudioListener>();

            ArenaCameraPose pose = ArenaCameraMath.ComputePose(
                MatchState.InitialPlayer1X / (float)MatchState.UnitsPerMeter,
                0f,
                MatchState.InitialPlayer2X / (float)MatchState.UnitsPerMeter,
                0f);
            cameraGo.transform.position = pose.Position;
            cameraGo.transform.LookAt(pose.LookAt);
            return cam;
        }

        private static GameObject CreateFighterCapsule(string name, Vector3 position, Material material)
        {
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = name;
            Collider col = capsule.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);

            capsule.transform.position = position;
            capsule.transform.localScale = new Vector3(0.75f, 0.9f, 0.75f);
            MeshRenderer renderer = capsule.GetComponent<MeshRenderer>();
            if (renderer != null && material != null) renderer.sharedMaterial = material;
            return capsule;
        }

        private static CharacterAnimatorDriver CreateFighterModel(
            string name,
            Vector3 position,
            float yawDeg,
            FighterAnimationSet animationSet,
            Material bodyMaterial,
            Material jointsMaterial)
        {
            GameObject yBotPrefab = ArenaAssetWiring.RequireAsset<GameObject>(MixamoImportPostprocessor.YBotAssetPath);
            GameObject modelGo = (GameObject)PrefabUtility.InstantiatePrefab(yBotPrefab);
            if (modelGo == null)
            {
                throw new InvalidOperationException($"[ArenaSceneBuilder] Failed to instantiate {MixamoImportPostprocessor.YBotAssetPath}.");
            }

            modelGo.name = name;
            modelGo.transform.position = position;
            modelGo.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            Animator animator = modelGo.GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            {
                throw new InvalidOperationException($"[ArenaSceneBuilder] '{name}' has missing Animator or non-Humanoid Avatar.");
            }

            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            AssignCelMaterialsToModel(modelGo, bodyMaterial, jointsMaterial);

            CharacterAnimatorDriver driver = modelGo.AddComponent<CharacterAnimatorDriver>();
            SerializedObject so = new SerializedObject(driver);
            so.FindProperty("animationSet").objectReferenceValue = animationSet;
            so.FindProperty("targetAnimator").objectReferenceValue = animator;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (so.FindProperty("animationSet").objectReferenceValue == null)
            {
                throw new InvalidOperationException($"[ArenaSceneBuilder] Failed to serialize animationSet on '{name}'.");
            }

            return driver;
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

        private static MatchHud CreateMatchHud(PanelSettings panelSettings, VisualTreeAsset hudUxml)
        {
            GameObject hudGo = new GameObject("MatchHud");
            UIDocument uiDoc = hudGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            uiDoc.visualTreeAsset = hudUxml;

            MatchHud hud = hudGo.AddComponent<MatchHud>();
            SerializedObject serializedHud = new SerializedObject(hud);
            serializedHud.FindProperty("uiDocument").objectReferenceValue = uiDoc;
            serializedHud.ApplyModifiedPropertiesWithoutUndo();
            return hud;
        }

        private static ArenaMenuOverlay CreateArenaOverlay(PanelSettings panelSettings, VisualTreeAsset overlayUxml)
        {
            GameObject overlayGo = new GameObject("ArenaOverlay");
            UIDocument uiDoc = overlayGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            uiDoc.visualTreeAsset = overlayUxml;

            MenuAudioPlayer audioPlayer = overlayGo.AddComponent<MenuAudioPlayer>();
            MenuSceneBuilder.AssignMenuAudioClips(audioPlayer);

            ArenaMenuOverlay overlay = overlayGo.AddComponent<ArenaMenuOverlay>();
            SerializedObject serializedOverlay = new SerializedObject(overlay);
            serializedOverlay.FindProperty("uiDocument").objectReferenceValue = uiDoc;
            serializedOverlay.FindProperty("menuAudio").objectReferenceValue = audioPlayer;
            serializedOverlay.ApplyModifiedPropertiesWithoutUndo();
            return overlay;
        }

        private static PanelSettings CreateOrUpdatePanelSettings()
        {
            PanelSettings settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            }

            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            settings.sortingOrder = 10;
            ThemeStyleSheet theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme != null) settings.themeStyleSheet = theme;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static void CreateMatchRunner(
            Transform fighter1,
            Transform fighter2,
            CharacterAnimatorDriver fighter1Model,
            CharacterAnimatorDriver fighter2Model,
            Transform cameraTransform,
            MatchHud matchHud,
            ArenaMenuOverlay menuOverlay,
            Material sparkMat,
            Material flashRingMat,
            Material dustMat,
            Material swordTrailMat,
            Material p1SwordMat,
            Material p2SwordMat,
            Material blockShieldMat)
        {
            GameObject runnerGo = new GameObject("MatchRunner");
            MatchRunner runner = runnerGo.AddComponent<MatchRunner>();
            FighterView fighterView = runnerGo.AddComponent<FighterView>();
            DebugHud debugHud = runnerGo.AddComponent<DebugHud>();
            HitEffects hitEffects = runnerGo.AddComponent<HitEffects>();
            CameraShake cameraShake = runnerGo.AddComponent<CameraShake>();
            CombatAudio combatAudio = runnerGo.AddComponent<CombatAudio>();

            SerializedObject serializedView = new SerializedObject(fighterView);
            serializedView.FindProperty("fighter1Visual").objectReferenceValue = fighter1;
            serializedView.FindProperty("fighter2Visual").objectReferenceValue = fighter2;
            serializedView.FindProperty("fighter1Model").objectReferenceValue = fighter1Model;
            serializedView.FindProperty("fighter2Model").objectReferenceValue = fighter2Model;
            serializedView.FindProperty("cameraTransform").objectReferenceValue = cameraTransform;
            serializedView.FindProperty("swordTrailMaterial").objectReferenceValue = swordTrailMat;
            serializedView.FindProperty("p1SwordBladeMaterial").objectReferenceValue = p1SwordMat;
            serializedView.FindProperty("p2SwordBladeMaterial").objectReferenceValue = p2SwordMat;
            serializedView.FindProperty("blockShieldMaterial").objectReferenceValue = blockShieldMat;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject serializedEffects = new SerializedObject(hitEffects);
            serializedEffects.FindProperty("sparkAdditiveMaterial").objectReferenceValue = sparkMat;
            serializedEffects.FindProperty("flashRingMaterial").objectReferenceValue = flashRingMat;
            serializedEffects.FindProperty("dustMaterial").objectReferenceValue = dustMat;
            serializedEffects.ApplyModifiedPropertiesWithoutUndo();

            ArenaAssetWiring.WireCombatAudio(combatAudio);

            SerializedObject serializedRunner = new SerializedObject(runner);
            ArenaAssetWiring.WireMatchRunnerAssets(serializedRunner);
            serializedRunner.FindProperty("fighterView").objectReferenceValue = fighterView;
            serializedRunner.FindProperty("debugHud").objectReferenceValue = debugHud;
            serializedRunner.FindProperty("matchHud").objectReferenceValue = matchHud;
            serializedRunner.FindProperty("menuOverlay").objectReferenceValue = menuOverlay;
            serializedRunner.FindProperty("hitEffects").objectReferenceValue = hitEffects;
            serializedRunner.FindProperty("cameraShake").objectReferenceValue = cameraShake;
            serializedRunner.FindProperty("combatAudio").objectReferenceValue = combatAudio;
            serializedRunner.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
