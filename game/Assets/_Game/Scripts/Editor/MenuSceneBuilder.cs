using System.IO;
using GamePK.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace GamePK.EditorTools
{
    public static class MenuSceneBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Menu.unity";
        private const string UiFolder = "Assets/_Game/UI";
        private const string AudioFolder = "Assets/_Game/Art/Audio";
        private const string PanelSettingsPath = UiFolder + "/MenuPanelSettings.asset";
        private const string ThemePath = UiFolder + "/MatchHudTheme.tss";
        private const string MenuUxmlPath = UiFolder + "/MenuUi.uxml";

        public const string MoveAudioPath = AudioFolder + "/rollover2.wav";
        public const string ConfirmAudioPath = AudioFolder + "/click1.wav";
        public const string BackAudioPath = AudioFolder + "/switch10.wav";

        [MenuItem("GamePK/Build Menu Scene")]
        public static void Build()
        {
            BrandingBuilder.Apply();
            EnsureFolderExists("Assets/_Game/Scenes");
            EnsureFolderExists(UiFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PanelSettings panelSettings = CreateOrUpdatePanelSettings(PanelSettingsPath, sortingOrder: 10);
            VisualTreeAsset menuUxml = ArenaAssetWiring.RequireAsset<VisualTreeAsset>(MenuUxmlPath);

            CreateCamera();
            CreateMenuUi(panelSettings, menuUxml);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
            {
                throw new IOException($"Failed to save scene at {ScenePath}");
            }

            BuildScript.SyncEditorBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[MenuSceneBuilder] Built {ScenePath} successfully.");
        }

        [MenuItem("GamePK/Build All Scenes")]
        public static void BuildAllScenes()
        {
            Build();
            ArenaSceneBuilder.Build();
            BuildScript.SyncEditorBuildSettings();
        }

        internal static PanelSettings CreateOrUpdatePanelSettings(string assetPath, int sortingOrder)
        {
            PanelSettings settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(assetPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, assetPath);
            }

            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            settings.sortingOrder = sortingOrder;

            ThemeStyleSheet theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme != null)
            {
                settings.themeStyleSheet = theme;
            }

            EditorUtility.SetDirty(settings);
            return settings;
        }

        internal static void AssignMenuAudioClips(MenuAudioPlayer audioPlayer)
        {
            SerializedObject serializedAudio = new SerializedObject(audioPlayer);
            AssignAudioClip(serializedAudio, "moveClip", MoveAudioPath);
            AssignAudioClip(serializedAudio, "confirmClip", ConfirmAudioPath);
            AssignAudioClip(serializedAudio, "backClip", BackAudioPath);
            serializedAudio.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateCamera()
        {
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";

            Camera cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.055f, 0.067f, 0.102f, 1f);
            cam.orthographic = true;

            cameraGo.AddComponent<AudioListener>();
        }

        private static void CreateMenuUi(PanelSettings panelSettings, VisualTreeAsset menuUxml)
        {
            GameObject menuGo = new GameObject("MenuUi");
            UIDocument uiDoc = menuGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            uiDoc.visualTreeAsset = menuUxml;

            MenuAudioPlayer audioPlayer = menuGo.AddComponent<MenuAudioPlayer>();
            AssignMenuAudioClips(audioPlayer);

            MenuController controller = menuGo.AddComponent<MenuController>();
            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("uiDocument").objectReferenceValue = uiDoc;
            serializedController.FindProperty("menuAudio").objectReferenceValue = audioPlayer;
            serializedController.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignAudioClip(SerializedObject so, string propertyName, string assetPath)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop == null)
            {
                throw new System.InvalidOperationException($"Missing property '{propertyName}' on MenuAudioPlayer.");
            }

            prop.objectReferenceValue = ArenaAssetWiring.RequireAsset<AudioClip>(assetPath);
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
