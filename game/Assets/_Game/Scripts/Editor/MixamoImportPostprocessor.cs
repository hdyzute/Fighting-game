using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    public sealed class MixamoImportPostprocessor : AssetPostprocessor
    {
        public const string MixamoFolder = "Assets/_Game/Art/Characters/Mixamo";
        public const string YBotAssetPath = MixamoFolder + "/Y_Bot.fbx";

        private static readonly HashSet<string> LoopClips = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Idle",
            "WalkForward",
            "WalkBack",
            "CrouchIdle",
            "Block",
            "CrouchBlock"
        };

        private static readonly HashSet<string> OriginalYClips = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "KnockDown",
            "GetUp"
        };

        private static readonly HashSet<string> NoBakeYClips = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Jump",
            "AirAttack",
            "Land"
        };

        private void OnPreprocessModel()
        {
            string normalized = NormalizePath(assetPath);
            if (!IsMixamoFbx(normalized))
            {
                return;
            }

            ModelImporter importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;

            if (IsYBotModel(normalized))
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = false;
                return;
            }

            importer.importAnimation = true;
            Avatar yBotAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(YBotAssetPath);
            if (yBotAvatar != null)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = yBotAvatar;
            }
            else
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            }
        }

        private void OnPreprocessAnimation()
        {
            string normalized = NormalizePath(assetPath);
            if (!IsMixamoFbx(normalized) || IsYBotModel(normalized))
            {
                return;
            }

            ModelImporter importer = (ModelImporter)assetImporter;
            string clipName = Path.GetFileNameWithoutExtension(normalized);

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
            }

            if (clips == null || clips.Length == 0)
            {
                return;
            }

            bool shouldLoop = LoopClips.Contains(clipName);
            bool useOriginalY = OriginalYClips.Contains(clipName);
            bool skipBakeY = NoBakeYClips.Contains(clipName);

            for (int i = 0; i < clips.Length; i++)
            {
                ModelImporterClipAnimation clip = clips[i];
                clip.name = clips.Length == 1 ? clipName : $"{clipName}_{i}";
                clip.loopTime = shouldLoop;

                // Xoay gốc: Bake Into Pose dựa theo Body Orientation.
                clip.lockRootRotation = true;
                clip.keepOriginalOrientation = false;

                // Vị trí ngang XZ: KHÔNG bake (applyRootMotion = false sẽ bỏ dịch chuyển hông).
                clip.lockRootPositionXZ = false;
                clip.keepOriginalPositionXZ = false;

                // Vị trí dọc Y: Jump/AirAttack/Land không bake; KnockDown/GetUp theo Original; còn lại theo Feet.
                if (skipBakeY)
                {
                    clip.lockRootHeightY = false;
                    clip.keepOriginalPositionY = false;
                    clip.heightFromFeet = false;
                }
                else if (useOriginalY)
                {
                    clip.lockRootHeightY = true;
                    clip.keepOriginalPositionY = true;
                    clip.heightFromFeet = false;
                }
                else
                {
                    clip.lockRootHeightY = true;
                    clip.keepOriginalPositionY = false;
                    clip.heightFromFeet = true;
                }

                clips[i] = clip;
            }

            importer.clipAnimations = clips;
        }

        [MenuItem("GamePK/Reimport Mixamo Assets")]
        public static void ReimportAll()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(YBotAssetPath) == null && !File.Exists(Path.GetFullPath(YBotAssetPath)))
            {
                throw new InvalidOperationException($"Missing required model {YBotAssetPath}");
            }

            // Nhập Y_Bot.fbx trước để Avatar luôn sẵn sàng cho toàn bộ clip.
            AssetDatabase.ImportAsset(YBotAssetPath, ImportAssetOptions.ForceUpdate);

            string fullDir = Path.GetFullPath(MixamoFolder);
            if (!Directory.Exists(fullDir))
            {
                return;
            }

            string[] files = Directory.GetFiles(fullDir, "*.fbx", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < files.Length; i++)
            {
                string fileName = Path.GetFileName(files[i]);
                string path = $"{MixamoFolder}/{fileName}";
                if (IsYBotModel(path))
                {
                    continue;
                }

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MixamoImportPostprocessor] Reimported {files.Length} FBX files in {MixamoFolder}.");
        }

        private static bool IsMixamoFbx(string normalizedPath)
        {
            return normalizedPath.StartsWith(MixamoFolder + "/", StringComparison.OrdinalIgnoreCase) &&
                   normalizedPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsYBotModel(string normalizedPath)
        {
            return string.Equals(normalizedPath, YBotAssetPath, StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizePath(string path)
        {
            return string.IsNullOrEmpty(path) ? string.Empty : path.Replace('\\', '/');
        }
    }
}
