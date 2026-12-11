using System.IO;
using GamePK.Combat;
using GamePK.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace GamePK.EditorTools
{
    public static class ArenaSceneBuilder
    {
        private const string ScenePath = "Assets/_Game/Scenes/Arena.unity";
        private const string MaterialsFolder = "Assets/_Game/Art/Materials";
        private const string AudioFolder = "Assets/_Game/Art/Audio";

        private const string FloorMaterialPath = MaterialsFolder + "/ArenaFloor.mat";
        private const string Fighter1MaterialPath = MaterialsFolder + "/Fighter1Blue.mat";
        private const string Fighter2MaterialPath = MaterialsFolder + "/Fighter2Red.mat";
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

            EnsureFolderExists("Assets/_Game/Scenes");
            EnsureFolderExists(MaterialsFolder);

            Material floorMat = CreateOrUpdateLitMaterial(FloorMaterialPath, new Color(0.28f, 0.30f, 0.34f));
            Material fighter1Mat = CreateOrUpdateLitMaterial(Fighter1MaterialPath, new Color(0.15f, 0.45f, 0.95f));
            Material fighter2Mat = CreateOrUpdateLitMaterial(Fighter2MaterialPath, new Color(0.92f, 0.22f, 0.22f));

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

            CreateMatchRunner(
                fighter1.transform,
                fighter2.transform,
                cameraTransform,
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

            SetBuildSettingsSceneOnly(ScenePath);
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

        private static void CreateMatchRunner(
            Transform fighter1,
            Transform fighter2,
            Transform cameraTransform,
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
            serializedAudio.ApplyModifiedPropertiesWithoutUndo();

            // Gán asset và component cho MatchRunner
            MoveAsset lightAsset = AssetDatabase.LoadAssetAtPath<MoveAsset>(MoveAssetBuilder.LightAssetPath);
            MoveAsset mediumAsset = AssetDatabase.LoadAssetAtPath<MoveAsset>(MoveAssetBuilder.MediumAssetPath);
            MoveAsset heavyAsset = AssetDatabase.LoadAssetAtPath<MoveAsset>(MoveAssetBuilder.HeavyAssetPath);
            FeelSettings feelAsset = AssetDatabase.LoadAssetAtPath<FeelSettings>(FeelSettingsBuilder.FeelSettingsAssetPath);

            SerializedObject serializedRunner = new SerializedObject(runner);
            serializedRunner.FindProperty("lightMove").objectReferenceValue = lightAsset;
            serializedRunner.FindProperty("mediumMove").objectReferenceValue = mediumAsset;
            serializedRunner.FindProperty("heavyMove").objectReferenceValue = heavyAsset;
            serializedRunner.FindProperty("feelSettings").objectReferenceValue = feelAsset;
            serializedRunner.FindProperty("fighterView").objectReferenceValue = fighterView;
            serializedRunner.FindProperty("debugHud").objectReferenceValue = debugHud;
            serializedRunner.FindProperty("hitEffects").objectReferenceValue = hitEffects;
            serializedRunner.FindProperty("cameraShake").objectReferenceValue = cameraShake;
            serializedRunner.FindProperty("combatAudio").objectReferenceValue = combatAudio;
            serializedRunner.ApplyModifiedPropertiesWithoutUndo();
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
