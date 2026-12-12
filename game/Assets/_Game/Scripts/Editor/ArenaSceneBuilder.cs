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
        private const string AudioFolder = "Assets/_Game/Art/Audio";
        private const string UiFolder = "Assets/_Game/UI";
        private const string PanelSettingsPath = UiFolder + "/MatchHudPanelSettings.asset";
        private const string OverlayPanelSettingsPath = UiFolder + "/ArenaOverlayPanelSettings.asset";
        private const string ThemePath = UiFolder + "/MatchHudTheme.tss";
        private const string HudUxmlPath = UiFolder + "/MatchHud.uxml";
        private const string OverlayUxmlPath = UiFolder + "/ArenaOverlay.uxml";

        private const string FloorMaterialPath = MaterialsFolder + "/ArenaFloor.mat";
        private const string Fighter1MaterialPath = MaterialsFolder + "/Fighter1Blue.mat";
        private const string Fighter2MaterialPath = MaterialsFolder + "/Fighter2Red.mat";
        private const string Fighter2ModelMaterialPath = MaterialsFolder + "/Fighter2YBotOrange.mat";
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

            EnsureFolderExists("Assets/_Game/Scenes");
            EnsureFolderExists(MaterialsFolder);
            EnsureFolderExists(UiFolder);

            PanelSettings panelSettings = CreateOrUpdatePanelSettings();
            PanelSettings overlayPanelSettings = MenuSceneBuilder.CreateOrUpdatePanelSettings(OverlayPanelSettingsPath, sortingOrder: 20);
            VisualTreeAsset hudUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudUxmlPath);
            VisualTreeAsset overlayUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(OverlayUxmlPath);
            FighterAnimationSet animationSet = AssetDatabase.LoadAssetAtPath<FighterAnimationSet>(AnimationBindingBuilder.AnimationSetAssetPath);

            Material floorMat = CreateOrUpdateLitMaterial(FloorMaterialPath, new Color(0.28f, 0.30f, 0.34f));
            Material fighter1Mat = CreateOrUpdateLitMaterial(Fighter1MaterialPath, new Color(0.15f, 0.45f, 0.95f));
            Material fighter2Mat = CreateOrUpdateLitMaterial(Fighter2MaterialPath, new Color(0.92f, 0.22f, 0.22f));
            Material fighter2ModelMat = CreateOrUpdateLitMaterial(Fighter2ModelMaterialPath, new Color(0.95f, 0.48f, 0.14f));

            Material sparkMat = CreateOrUpdateAdditiveMaterial(SparkMaterialPath);
            Material flashRingMat = CreateOrUpdateAdditiveMaterial(FlashRingMaterialPath);
            Material dustMat = CreateOrUpdateSpritesDefaultMaterial(DustMaterialPath, Color.white);
            Material swordTrailMat = CreateOrUpdateSpritesDefaultMaterial(SwordTrailMaterialPath, Color.white);
            Material blockShieldMat = CreateOrUpdateSpritesDefaultMaterial(BlockShieldMaterialPath, new Color(0.55f, 0.90f, 1.0f, 0.85f));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Transform cameraTransform = CreateCamera();
            CreateDirectionalLight();
            CreateFloor(floorMat);

            float p1X = MatchState.InitialPlayer1X / (float)MatchState.UnitsPerMeter;
            float p2X = MatchState.InitialPlayer2X / (float)MatchState.UnitsPerMeter;

            GameObject fighter1 = CreateFighterCapsule("Fighter1", new Vector3(p1X, 0.9f, 0f), fighter1Mat);
            GameObject fighter2 = CreateFighterCapsule("Fighter2", new Vector3(p2X, 0.9f, 0f), fighter2Mat);
            CharacterAnimatorDriver fighter1Model = CreateFighterModel("Fighter1Model", new Vector3(p1X, 0f, 0f), 105f, animationSet, null);
            CharacterAnimatorDriver fighter2Model = CreateFighterModel("Fighter2Model", new Vector3(p2X, 0f, 0f), -105f, animationSet, fighter2ModelMat);
            MatchHud matchHud = CreateMatchHud(panelSettings, hudUxml);
            ArenaMenuOverlay menuOverlay = CreateArenaOverlay(overlayPanelSettings, overlayUxml);

            CreateMatchRunner(
                fighter1.transform,
                fighter2.transform,
                fighter1Model,
                fighter2Model,
                cameraTransform,
                matchHud,
                menuOverlay,
                sparkMat,
                flashRingMat,
                dustMat,
                swordTrailMat,
                blockShieldMat);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
            {
                throw new IOException($"Failed to save scene at {ScenePath}");
            }

            BuildScript.SyncEditorBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[ArenaSceneBuilder] Built {ScenePath} successfully.");
        }

        private static Transform CreateCamera()
        {
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";

            Camera cam = cameraGo.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;

            cameraGo.AddComponent<AudioListener>();

            cameraGo.transform.position = new Vector3(0f, 2.1f, -11f);
            cameraGo.transform.LookAt(new Vector3(0f, 1.0f, 0f));
            return cameraGo.transform;
        }

        private static void CreateDirectionalLight()
        {
            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.9f);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;

            lightGo.transform.position = new Vector3(0f, 6f, 0f);
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static void CreateFloor(Material material)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            RemoveCollider(floor);

            floor.transform.position = new Vector3(0f, -0.1f, 0f);
            floor.transform.localScale = new Vector3(16f, 0.2f, 6f);

            MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static GameObject CreateFighterCapsule(string name, Vector3 position, Material material)
        {
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = name;
            RemoveCollider(capsule);

            capsule.transform.position = position;
            capsule.transform.localScale = new Vector3(0.75f, 0.9f, 0.75f);

            MeshRenderer renderer = capsule.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            return capsule;
        }

        private static CharacterAnimatorDriver CreateFighterModel(
            string name,
            Vector3 position,
            float yawDeg,
            FighterAnimationSet animationSet,
            Material overrideTint)
        {
            GameObject yBotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MixamoImportPostprocessor.YBotAssetPath);
            if (yBotPrefab == null)
            {
                Debug.LogWarning($"[ArenaSceneBuilder] Missing {MixamoImportPostprocessor.YBotAssetPath}; skipping 3D model {name}.");
                return null;
            }

            GameObject modelGo = (GameObject)PrefabUtility.InstantiatePrefab(yBotPrefab);
            modelGo.name = name;
            modelGo.transform.position = position;
            modelGo.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            Animator animator = modelGo.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            CharacterAnimatorDriver driver = modelGo.AddComponent<CharacterAnimatorDriver>();
            SerializedObject so = new SerializedObject(driver);
            so.FindProperty("animationSet").objectReferenceValue = animationSet;
            so.FindProperty("targetAnimator").objectReferenceValue = animator;
            so.FindProperty("overrideTintMaterial").objectReferenceValue = overrideTint;
            so.ApplyModifiedPropertiesWithoutUndo();
            return driver;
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
            if (theme != null)
            {
                settings.themeStyleSheet = theme;
            }

            EditorUtility.SetDirty(settings);
            return settings;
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
            Material blockShieldMat)
        {
            GameObject runnerGo = new GameObject("MatchRunner");
            MatchRunner runner = runnerGo.AddComponent<MatchRunner>();
            FighterView fighterView = runnerGo.AddComponent<FighterView>();
            DebugHud debugHud = runnerGo.AddComponent<DebugHud>();
            HitEffects hitEffects = runnerGo.AddComponent<HitEffects>();
            CameraShake cameraShake = runnerGo.AddComponent<CameraShake>();
            CombatAudio combatAudio = runnerGo.AddComponent<CombatAudio>();

            // Gán tham chiếu cho FighterView
            SerializedObject serializedView = new SerializedObject(fighterView);
            serializedView.FindProperty("fighter1Visual").objectReferenceValue = fighter1;
            serializedView.FindProperty("fighter2Visual").objectReferenceValue = fighter2;
            serializedView.FindProperty("fighter1Model").objectReferenceValue = fighter1Model;
            serializedView.FindProperty("fighter2Model").objectReferenceValue = fighter2Model;
            serializedView.FindProperty("cameraTransform").objectReferenceValue = cameraTransform;
            serializedView.FindProperty("swordTrailMaterial").objectReferenceValue = swordTrailMat;
            serializedView.FindProperty("blockShieldMaterial").objectReferenceValue = blockShieldMat;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            // Gán material cho HitEffects
            SerializedObject serializedEffects = new SerializedObject(hitEffects);
            serializedEffects.FindProperty("sparkAdditiveMaterial").objectReferenceValue = sparkMat;
            serializedEffects.FindProperty("flashRingMaterial").objectReferenceValue = flashRingMat;
            serializedEffects.FindProperty("dustMaterial").objectReferenceValue = dustMat;
            serializedEffects.ApplyModifiedPropertiesWithoutUndo();

            // Gán âm thanh CC0 Kenney cho CombatAudio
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

            // Gán đủ 9 file chiêu, FeelSettings và component cho MatchRunner
            SerializedObject serializedRunner = new SerializedObject(runner);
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
            serializedRunner.FindProperty("feelSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<FeelSettings>(FeelSettingsBuilder.FeelSettingsAssetPath);
            serializedRunner.FindProperty("cpuEasyProfile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<CpuProfileAsset>(CpuProfileBuilder.EasyAssetPath);
            serializedRunner.FindProperty("cpuNormalProfile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<CpuProfileAsset>(CpuProfileBuilder.NormalAssetPath);
            serializedRunner.FindProperty("cpuHardProfile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<CpuProfileAsset>(CpuProfileBuilder.HardAssetPath);
            serializedRunner.FindProperty("fighterView").objectReferenceValue = fighterView;
            serializedRunner.FindProperty("debugHud").objectReferenceValue = debugHud;
            serializedRunner.FindProperty("matchHud").objectReferenceValue = matchHud;
            serializedRunner.FindProperty("menuOverlay").objectReferenceValue = menuOverlay;
            serializedRunner.FindProperty("hitEffects").objectReferenceValue = hitEffects;
            serializedRunner.FindProperty("cameraShake").objectReferenceValue = cameraShake;
            serializedRunner.FindProperty("combatAudio").objectReferenceValue = combatAudio;
            serializedRunner.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignMoveAsset(SerializedObject so, string propertyName, string assetPath)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.objectReferenceValue = AssetDatabase.LoadAssetAtPath<MoveAsset>(assetPath);
            }
        }

        private static void AssignAudioClip(SerializedObject so, string propertyName, string assetPath)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            }
        }

        private static void AssignAudioClips(SerializedObject so, string propertyName, string[] assetPaths)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop == null)
            {
                return;
            }

            prop.arraySize = assetPaths.Length;
            for (int i = 0; i < assetPaths.Length; i++)
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPaths[i]);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = clip;
            }
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }
        }

        private static Material CreateOrUpdateLitMaterial(string assetPath, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = LoadOrCreateMaterial(assetPath, shader);
            ApplyColor(mat, color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateAdditiveMaterial(string assetPath)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            Material mat = LoadOrCreateMaterial(assetPath, shader);

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f); // Additive
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            ApplyColor(mat, Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateSpritesDefaultMaterial(string assetPath, Color color)
        {
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = LoadOrCreateMaterial(assetPath, shader);
            ApplyColor(mat, color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadOrCreateMaterial(string assetPath, Shader shader)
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

        private static void ApplyColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }

        private static void SetBuildSettingsSceneOnly(string scenePath)
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(scenePath, true)
            };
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
