using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using GamePK.Runtime;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    public readonly struct ImpactTimeEntryReport
    {
        public string Label { get; }
        public AnimationSlot Slot { get; }
        public string ClipName { get; }
        public bool IsFallback { get; }
        public float OldImpactTime { get; }
        public float SuggestedImpactTime { get; }
        public float SuggestedStartTime { get; }
        public float SuggestedEndTime { get; }
        public float DeltaSamples60Hz { get; }
        public float DistToHitbox { get; }
        public bool HasError { get; }
        public string Reason { get; }

        public ImpactTimeEntryReport(
            string label,
            AnimationSlot slot,
            string clipName,
            bool isFallback,
            float oldImpactTime,
            float suggestedImpactTime,
            float suggestedStartTime,
            float suggestedEndTime,
            float deltaSamples60Hz,
            float distToHitbox,
            bool hasError,
            string reason)
        {
            Label = label;
            Slot = slot;
            ClipName = clipName;
            IsFallback = isFallback;
            OldImpactTime = oldImpactTime;
            SuggestedImpactTime = suggestedImpactTime;
            SuggestedStartTime = suggestedStartTime;
            SuggestedEndTime = suggestedEndTime;
            DeltaSamples60Hz = deltaSamples60Hz;
            DistToHitbox = distToHitbox;
            HasError = hasError;
            Reason = reason;
        }
    }

    public sealed class ImpactTimeProfileReport
    {
        public string ProfileName { get; }
        public string ModelName { get; }
        public float MeasuredScale { get; }
        public IReadOnlyList<ImpactTimeEntryReport> Entries { get; }
        public string ReportFilePath { get; }

        public ImpactTimeProfileReport(
            string profileName,
            string modelName,
            float measuredScale,
            IReadOnlyList<ImpactTimeEntryReport> entries,
            string reportFilePath)
        {
            ProfileName = profileName;
            ModelName = modelName;
            MeasuredScale = measuredScale;
            Entries = entries;
            ReportFilePath = reportFilePath;
        }
    }

    public static class ImpactTimeProfileMeasurer
    {
        [MenuItem("GamePK/Measure ImpactTimes For Selected Profile")]
        public static void MeasureSelectedProfile()
        {
            FighterVisualProfile selected = Selection.activeObject as FighterVisualProfile;
            if (selected == null)
            {
                throw new InvalidOperationException(
                    "[ImpactTimeProfileMeasurer] Please select a FighterVisualProfile asset in the Project window.");
            }

            ImpactTimeProfileReport report = MeasureProfile(selected, writeLogReport: true);
            Debug.Log($"[ImpactTimeProfileMeasurer] Measured '{report.ProfileName}' (scale={report.MeasuredScale:F3}). Report saved to: {report.ReportFilePath}");
        }

        [MenuItem("GamePK/Measure ImpactTimes For Selected Profile", true)]
        public static bool ValidateMeasureSelectedProfileMenu()
        {
            return Selection.activeObject is FighterVisualProfile;
        }

        public static void MeasureDefaultYBotProfile()
        {
            FighterVisualProfile p1 = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP1ProfilePath);
            if (p1 == null)
            {
                throw new InvalidOperationException(
                    $"[ImpactTimeProfileMeasurer] Default profile missing at {FighterVisualBuilder.DefaultP1ProfilePath}.");
            }

            ImpactTimeProfileReport report = MeasureProfile(p1, writeLogReport: true);
            Debug.Log($"[ImpactTimeProfileMeasurer] Default YBot report saved to: {report.ReportFilePath}");
        }

        public static void MeasureLangSuongProfile()
        {
            FighterVisualProfile langSuong = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.LangSuongProfilePath);
            if (langSuong == null)
            {
                langSuong = FighterVisualBuilder.EnsureLangSuongProfile();
            }

            ImpactTimeProfileReport report = MeasureProfile(langSuong, writeLogReport: true);
            Debug.Log($"[ImpactTimeProfileMeasurer] LangSuong report saved to: {report.ReportFilePath}");
        }

        public static ImpactTimeProfileReport MeasureProfile(
            FighterVisualProfile profile,
            bool writeLogReport = true,
            string customLogPath = null)
        {
            if (profile == null)
            {
                throw new InvalidOperationException("[ImpactTimeProfileMeasurer] FighterVisualProfile is null.");
            }

            string profileName = string.IsNullOrEmpty(profile.name) ? "UnnamedProfile" : profile.name;
            if (profile.ModelPrefab == null)
            {
                throw new InvalidOperationException(
                    $"[ImpactTimeProfileMeasurer] Profile '{profileName}': missing ModelPrefab.");
            }

            if (profile.AnimationSet == null)
            {
                throw new InvalidOperationException(
                    $"[ImpactTimeProfileMeasurer] Profile '{profileName}': missing FighterAnimationSet.");
            }

            GameObject instance = null;
            bool startedAnimMode = false;
            List<ImpactTimeEntryReport> entries = new List<ImpactTimeEntryReport>(ImpactTimeCalibrator.All13Moves.Length);
            float measuredScale;

            try
            {
                instance = PrefabUtility.IsPartOfPrefabAsset(profile.ModelPrefab)
                    ? (GameObject)PrefabUtility.InstantiatePrefab(profile.ModelPrefab)
                    : UnityEngine.Object.Instantiate(profile.ModelPrefab);

                if (instance == null)
                {
                    throw new InvalidOperationException(
                        $"[ImpactTimeProfileMeasurer] Profile '{profileName}': failed to instantiate ModelPrefab '{profile.ModelPrefab.name}'.");
                }

                instance.name = "__TempImpactMeasure_" + profileName;
                instance.hideFlags = HideFlags.HideAndDontSave;
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.Euler(0f, ImpactTimeCalibrator.CalibrationYawDeg, 0f);
                instance.transform.localScale = Vector3.one * profile.DisplayScale;
                measuredScale = instance.transform.localScale.x;

                Animator animator = instance.GetComponentInChildren<Animator>(true);
                if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
                {
                    throw new InvalidOperationException(
                        $"[ImpactTimeProfileMeasurer] Profile '{profileName}': ModelPrefab '{profile.ModelPrefab.name}' has missing Animator or non-Humanoid Avatar.");
                }

                animator.applyRootMotion = false;
                Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (rightHand == null)
                {
                    throw new InvalidOperationException(
                        $"[ImpactTimeProfileMeasurer] Profile '{profileName}': RightHand bone not found on Humanoid avatar.");
                }

                if (!AnimationMode.InAnimationMode())
                {
                    AnimationMode.StartAnimationMode();
                    startedAnimMode = true;
                }

                for (int i = 0; i < ImpactTimeCalibrator.All13Moves.Length; i++)
                {
                    ImpactTimeCalibrator.MoveEntry moveEntry = ImpactTimeCalibrator.All13Moves[i];
                    entries.Add(MeasureMoveEntry(
                        instance,
                        rightHand,
                        profile.AnimationSet,
                        profile.SwordLocalOffset,
                        profile.SwordLocalRotation,
                        moveEntry));
                }
            }
            finally
            {
                if (startedAnimMode && AnimationMode.InAnimationMode())
                {
                    AnimationMode.StopAnimationMode();
                }

                if (instance != null)
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }

            string reportPath = null;
            if (writeLogReport)
            {
                reportPath = string.IsNullOrEmpty(customLogPath)
                    ? GetDefaultReportPath(profileName)
                    : customLogPath;
                WriteReportFile(reportPath, profileName, profile.ModelPrefab.name, measuredScale, profile.AnimationSet.name, entries);
            }

            return new ImpactTimeProfileReport(profileName, profile.ModelPrefab.name, measuredScale, entries, reportPath);
        }

        private static ImpactTimeEntryReport MeasureMoveEntry(
            GameObject instance,
            Transform rightHand,
            FighterAnimationSet animSet,
            Vector3 swordOffset,
            Quaternion swordRotation,
            ImpactTimeCalibrator.MoveEntry entry)
        {
            MoveAsset move = AssetDatabase.LoadAssetAtPath<MoveAsset>(entry.MovePath);
            if (move == null)
            {
                return new ImpactTimeEntryReport(entry.Label, entry.Slot, "-", false, 0f, 0f, 0f, 0f, 0f, -1f, true, $"Missing MoveAsset ({entry.MovePath})");
            }

            AnimationBinding direct = animSet.GetDirectBinding(entry.Slot);
            AnimationBinding resolved = animSet.Resolve(entry.Slot);
            if (resolved == null || resolved.Clip == null)
            {
                return new ImpactTimeEntryReport(entry.Label, entry.Slot, "-", true, 0f, 0f, 0f, 0f, 0f, -1f, true, "Missing AnimationClip (direct and fallback)");
            }

            bool isFallback = direct == null || direct.Clip == null;
            Rect hitbox = ImpactTimeCalibrator.BuildHitboxRect(move);
            float oldImpact = resolved.ImpactTime;

            // Đo thử trên biến cục bộ, tuyệt đối không sửa AnimationBinding gốc.
            ImpactTimeCalibrator.ComputeSuggestedTimings(
                instance,
                rightHand,
                resolved.Clip,
                oldImpact,
                hitbox,
                entry.Slot,
                out float suggestedStart,
                out float suggestedImpact,
                out float suggestedEnd,
                swordOffset,
                swordRotation);

            AnimationMode.SampleAnimationClip(instance, resolved.Clip, suggestedImpact);
            ImpactTimeCalibrator.ComputeSwordSegment(rightHand, swordOffset, swordRotation, out Vector3 hilt, out Vector3 tip);
            float dist = ImpactTimeCalibrator.DistanceSegmentToRect(hilt, tip, hitbox);
            float deltaSamples = Mathf.Round((suggestedImpact - oldImpact) * 60f * 100f) / 100f;

            return new ImpactTimeEntryReport(
                entry.Label,
                entry.Slot,
                resolved.Clip.name,
                isFallback,
                oldImpact,
                suggestedImpact,
                suggestedStart,
                suggestedEnd,
                deltaSamples,
                dist,
                false,
                "OK");
        }

        public static string GetDefaultReportPath(string profileName)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string logsDir = Path.Combine(projectRoot, "Logs");
            Directory.CreateDirectory(logsDir);
            return Path.Combine(logsDir, $"impact_time_{SanitizeFileName(profileName)}.txt");
        }

        private static void WriteReportFile(
            string path,
            string profileName,
            string modelName,
            float measuredScale,
            string animSetName,
            IReadOnlyList<ImpactTimeEntryReport> entries)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            StringBuilder sb = new StringBuilder(2048);
            sb.AppendLine("=== ImpactTime Dry-Run Measurement Report ===");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Profile={0} | Model={1} | MeasuredScale={2:F3} | AnimSet={3} | Yaw={4:F1}deg",
                profileName, modelName, measuredScale, animSetName, ImpactTimeCalibrator.CalibrationYawDeg));
            sb.AppendLine("Mode=DRY_RUN (khong sua AnimationBinding, khong luu asset, khong dung lai scene)");
            sb.AppendLine("Gioi han cach do hien tai: dung offset/goc kiem co dinh cua SwordVisual, chieu dai luoi kiem co dinh 0.92m khong co gian theo DisplayScale, don tren khong gia dinh do cao 0.9m, va diem so uu tien tam voi/toc do heuristic.");
            sb.AppendLine("Move | Clip | Fallback | OldImpact(s) | SuggestedImpact(s) | Delta(1/60s) | DistToHitbox(m) | Status");

            for (int i = 0; i < entries.Count; i++)
            {
                ImpactTimeEntryReport e = entries[i];
                if (e.HasError)
                {
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "{0} | {1} | {2} | - | - | - | - | ERROR: {3}",
                        e.Label, e.ClipName, e.IsFallback ? "Yes" : "No", e.Reason));
                }
                else
                {
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "{0} | {1} | {2} | {3:F3} | {4:F3} | {5:+0.00;-0.00;0.00} | {6:F3} | {7}",
                        e.Label, e.ClipName, e.IsFallback ? "Yes" : "No", e.OldImpactTime, e.SuggestedImpactTime, e.DeltaSamples60Hz, e.DistToHitbox, e.Reason));
                }
            }

            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        private static string SanitizeFileName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Unnamed";
            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                sb.Append(Array.IndexOf(invalid, c) >= 0 || c == ' ' ? '_' : c);
            }

            return sb.ToString();
        }
    }
}
