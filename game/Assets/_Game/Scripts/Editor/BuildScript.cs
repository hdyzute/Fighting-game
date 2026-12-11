using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GamePK.EditorTools
{
    public static class BuildScript
    {
        public const string MenuScenePath = "Assets/_Game/Scenes/Menu.unity";
        public const string ArenaScenePath = "Assets/_Game/Scenes/Arena.unity";
        private const string WindowsOutputPath = "Builds/GamePK.exe";

        public static void SyncEditorBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(ArenaScenePath, true)
            };
        }

        [MenuItem("GamePK/Build Windows 64-bit")]
        public static void BuildWindows()
        {
            SyncEditorBuildSettings();

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string fullOutputPath = Path.Combine(projectRoot, WindowsOutputPath);
            string outputDir = Path.GetDirectoryName(fullOutputPath);
            if (!string.IsNullOrEmpty(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { MenuScenePath, ArenaScenePath },
                locationPathName = fullOutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[BuildScript] Windows build failed: {summary.result} (errors: {summary.totalErrors})");
                throw new InvalidOperationException($"Windows build failed with result {summary.result}.");
            }

            Debug.Log($"[BuildScript] Built Windows player successfully at {fullOutputPath} ({summary.totalSize} bytes).");
        }
    }
}
