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
        // Đổi nhân vật P1/P2 chỉ cần sửa 1 dòng đường dẫn hồ sơ dưới đây rồi chạy ArenaSceneBuilder.Build().
        public const string ActiveP1ProfilePath = FighterVisualBuilder.LangSuongProfilePath;
        public const string ActiveP2ProfilePath = FighterVisualBuilder.DefaultP2ProfilePath;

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
        private const string P1SwordGlowMatPath = MaterialsFolder + "/P1IceSwordGlow.mat";
        private const string P2SwordGlowMatPath = MaterialsFolder + "/P2IceSwordGlow.mat";
        private const string JianBladeMatPath = MaterialsFolder + "/JianBlade.mat";
        private const string JianGuardMatPath = MaterialsFolder + "/JianGuard.mat";
        private const string JianGripMatPath = MaterialsFolder + "/JianGrip.mat";
        private const string JianTasselMatPath = MaterialsFolder + "/JianTassel.mat";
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

            FighterVisualBuilder.EnsureDefaultProfiles(
                out _,
                out _);
            FighterVisualBuilder.EnsureLangSuongProfile();

            FighterVisualProfile p1Profile = ArenaAssetWiring.RequireAsset<FighterVisualProfile>(ActiveP1ProfilePath);
            FighterVisualProfile p2Profile = ArenaAssetWiring.RequireAsset<FighterVisualProfile>(ActiveP2ProfilePath);

            Build(p1Profile, p2Profile);
        }

        public static void Build(FighterVisualProfile p1Profile, FighterVisualProfile p2Profile)
        {
            FighterVisualBuilder.ValidateProfileOrThrow(p1Profile, "P1");
            FighterVisualBuilder.ValidateProfileOrThrow(p2Profile, "P2");

            string p1AssetPath = AssetDatabase.GetAssetPath(p1Profile);
            string p2AssetPath = AssetDatabase.GetAssetPath(p2Profile);

            ArenaAssetWiring.EnsureFolderExists("Assets/_Game/Scenes");
            ArenaAssetWiring.EnsureFolderExists(MaterialsFolder);
            ArenaAssetWiring.EnsureFolderExists(UiFolder);

            // Tạo scene mới TRƯỚC khi nạp asset để Resources.UnloadUnusedAssets không gỡ mất ScriptableObject.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            if (!string.IsNullOrEmpty(p1AssetPath))
            {
                p1Profile = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(p1AssetPath);
            }

            if (!string.IsNullOrEmpty(p2AssetPath))
            {
                p2Profile = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(p2AssetPath);
            }

            FighterVisualBuilder.ValidateProfileOrThrow(p1Profile, "P1");
            FighterVisualBuilder.ValidateProfileOrThrow(p2Profile, "P2");

            PanelSettings panelSettings = CreateOrUpdatePanelSettings();
            PanelSettings overlayPanelSettings = MenuSceneBuilder.CreateOrUpdatePanelSettings(OverlayPanelSettingsPath, sortingOrder: 20);
            VisualTreeAsset hudUxml = ArenaAssetWiring.RequireAsset<VisualTreeAsset>(HudUxmlPath);
            VisualTreeAsset overlayUxml = ArenaAssetWiring.RequireAsset<VisualTreeAsset>(OverlayUxmlPath);

            Material fighter1CapsuleMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(Fighter1CapsuleMatPath, new Color(0.15f, 0.45f, 0.95f));
            Material fighter2CapsuleMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(Fighter2CapsuleMatPath, new Color(0.92f, 0.22f, 0.22f));

            Material p1SwordGlow = ArenaEnvironmentBuilder.CreateSwordGlowMaterial(
                P1SwordGlowMatPath,
                new Color(0.55f, 1.38f, 1.85f, 1f),
                new Color(1.25f, 1.80f, 2.05f, 1f));
            Material p2SwordGlow = ArenaEnvironmentBuilder.CreateSwordGlowMaterial(
                P2SwordGlowMatPath,
                new Color(0.62f, 1.28f, 1.72f, 1f),
                new Color(1.20f, 1.72f, 1.96f, 1f));
            Material jianBladeMat = ArenaEnvironmentBuilder.CreateCelMaterial(
                JianBladeMatPath,
                baseColor: new Color(0.82f, 0.92f, 0.98f, 1f),
                shadowColor: new Color(0.42f, 0.56f, 0.72f, 1f),
                accentColor: new Color(0.60f, 0.90f, 1.0f, 1f),
                rimColor: new Color(0.78f, 0.96f, 1.0f, 1f),
                outlineWidth: 0.0018f,
                accentAmount: 0.28f);
            Material jianGuardMat = ArenaEnvironmentBuilder.CreateCelMaterial(
                JianGuardMatPath,
                baseColor: new Color(0.84f, 0.88f, 0.93f, 1f),
                shadowColor: new Color(0.46f, 0.52f, 0.62f, 1f),
                accentColor: new Color(0.68f, 0.86f, 0.96f, 1f),
                rimColor: new Color(0.85f, 0.95f, 1.0f, 1f),
                outlineWidth: 0.0018f,
                accentAmount: 0.18f);
            Material jianGripMat = ArenaEnvironmentBuilder.CreateCelMaterial(
                JianGripMatPath,
                baseColor: new Color(0.14f, 0.22f, 0.36f, 1f),
                shadowColor: new Color(0.07f, 0.11f, 0.20f, 1f),
                accentColor: new Color(0.28f, 0.44f, 0.64f, 1f),
                rimColor: new Color(0.50f, 0.72f, 0.92f, 1f),
                outlineWidth: 0.0018f,
                accentAmount: 0.15f);
            Material jianTasselMat = ArenaEnvironmentBuilder.CreateCelMaterial(
                JianTasselMatPath,
                baseColor: new Color(0.49f, 0.78f, 0.91f, 1f),
                shadowColor: new Color(0.24f, 0.48f, 0.68f, 1f),
                accentColor: new Color(0.70f, 0.92f, 1.0f, 1f),
                rimColor: new Color(0.80f, 0.96f, 1.0f, 1f),
                outlineWidth: 0.0016f,
                accentAmount: 0.22f);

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
            CharacterAnimatorDriver fighter1Model = FighterVisualBuilder.CreateFighterModel("Fighter1Model", "P1", new Vector3(p1X, 0f, 0f), 105f, p1Profile);
            CharacterAnimatorDriver fighter2Model = FighterVisualBuilder.CreateFighterModel("Fighter2Model", "P2", new Vector3(p2X, 0f, 0f), -105f, p2Profile);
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
                jianBladeMat,
                jianGuardMat,
                jianGripMat,
                jianTasselMat,
                blockShieldMat);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException($"Failed to save scene at {ScenePath}");
            }

            BuildScript.SyncEditorBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ArenaSceneBuilder] Built {ScenePath} successfully (P1={p1Profile.name}, P2={p2Profile.name}).");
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
            Material jianBladeMat,
            Material jianGuardMat,
            Material jianGripMat,
            Material jianTasselMat,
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
            serializedView.FindProperty("jianBladeMaterial").objectReferenceValue = jianBladeMat;
            serializedView.FindProperty("jianGuardMaterial").objectReferenceValue = jianGuardMat;
            serializedView.FindProperty("jianGripMaterial").objectReferenceValue = jianGripMat;
            serializedView.FindProperty("jianTasselMaterial").objectReferenceValue = jianTasselMat;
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
