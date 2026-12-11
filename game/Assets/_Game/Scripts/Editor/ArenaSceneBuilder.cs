using System.IO;
using GamePK.Combat;
using GamePK.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GamePK.EditorTools
{
    public static class ArenaSceneBuilder
    {
        private const string ScenePath = "Assets/_Game/Scenes/Arena.unity";
        private const string MaterialsFolder = "Assets/_Game/Art/Materials";
        private const string FloorMaterialPath = MaterialsFolder + "/ArenaFloor.mat";
        private const string Fighter1MaterialPath = MaterialsFolder + "/Fighter1Blue.mat";
        private const string Fighter2MaterialPath = MaterialsFolder + "/Fighter2Red.mat";

        [MenuItem("GamePK/Build Arena Scene")]
        public static void Build()
        {
            MoveAssetBuilder.Build();
            EnsureFolderExists("Assets/_Game/Scenes");
            EnsureFolderExists(MaterialsFolder);

            Material floorMat = CreateOrUpdateMaterial(FloorMaterialPath, new Color(0.28f, 0.30f, 0.34f));
            Material fighter1Mat = CreateOrUpdateMaterial(Fighter1MaterialPath, new Color(0.15f, 0.45f, 0.95f));
            Material fighter2Mat = CreateOrUpdateMaterial(Fighter2MaterialPath, new Color(0.92f, 0.22f, 0.22f));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Transform cameraTransform = CreateCamera();
            CreateDirectionalLight();
            CreateFloor(floorMat);

            float p1X = MatchState.InitialPlayer1X / (float)MatchState.UnitsPerMeter;
            float p2X = MatchState.InitialPlayer2X / (float)MatchState.UnitsPerMeter;

            GameObject fighter1 = CreateFighterCapsule("Fighter1", new Vector3(p1X, 0.9f, 0f), fighter1Mat);
            GameObject fighter2 = CreateFighterCapsule("Fighter2", new Vector3(p2X, 0.9f, 0f), fighter2Mat);

            CreateMatchRunner(fighter1.transform, fighter2.transform, cameraTransform);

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

        private static void CreateMatchRunner(Transform fighter1, Transform fighter2, Transform cameraTransform)
        {
            GameObject runnerGo = new GameObject("MatchRunner");
            MatchRunner runner = runnerGo.AddComponent<MatchRunner>();

            MoveAsset lightAsset = AssetDatabase.LoadAssetAtPath<MoveAsset>(MoveAssetBuilder.LightAssetPath);
            MoveAsset mediumAsset = AssetDatabase.LoadAssetAtPath<MoveAsset>(MoveAssetBuilder.MediumAssetPath);
            MoveAsset heavyAsset = AssetDatabase.LoadAssetAtPath<MoveAsset>(MoveAssetBuilder.HeavyAssetPath);

            SerializedObject serializedRunner = new SerializedObject(runner);
            serializedRunner.FindProperty("fighter1Visual").objectReferenceValue = fighter1;
            serializedRunner.FindProperty("fighter2Visual").objectReferenceValue = fighter2;
            serializedRunner.FindProperty("cameraTransform").objectReferenceValue = cameraTransform;
            serializedRunner.FindProperty("lightMove").objectReferenceValue = lightAsset;
            serializedRunner.FindProperty("mediumMove").objectReferenceValue = mediumAsset;
            serializedRunner.FindProperty("heavyMove").objectReferenceValue = heavyAsset;
            serializedRunner.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }
        }

        private static Material CreateOrUpdateMaterial(string assetPath, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                ApplyColor(mat, color);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                if (shader != null && mat.shader != shader)
                {
                    mat.shader = shader;
                }

                ApplyColor(mat, color);
                EditorUtility.SetDirty(mat);
            }

            return mat;
        }

        private static void ApplyColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }

            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }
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
