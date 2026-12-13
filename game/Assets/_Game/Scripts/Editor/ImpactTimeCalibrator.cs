using System;
using System.Collections.Generic;
using GamePK.Combat;
using GamePK.Runtime;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    public static class ImpactTimeCalibrator
    {
        private const float UnitsToMeters = 1f / MatchState.UnitsPerMeter;
        internal const float CalibrationYawDeg = 105f;

        internal struct MoveEntry
        {
            public string Label;
            public AnimationSlot Slot;
            public string MovePath;
        }

        internal static readonly MoveEntry[] All13Moves =
        {
            new MoveEntry { Label = "Light", Slot = AnimationSlot.AttackLight, MovePath = MoveAssetBuilder.LightAssetPath },
            new MoveEntry { Label = "Medium", Slot = AnimationSlot.AttackMedium, MovePath = MoveAssetBuilder.MediumAssetPath },
            new MoveEntry { Label = "Heavy", Slot = AnimationSlot.AttackHeavy, MovePath = MoveAssetBuilder.HeavyAssetPath },
            new MoveEntry { Label = "CrouchLight", Slot = AnimationSlot.CrouchLight, MovePath = MoveAssetBuilder.CrouchLightAssetPath },
            new MoveEntry { Label = "CrouchMedium", Slot = AnimationSlot.CrouchMedium, MovePath = MoveAssetBuilder.CrouchMediumAssetPath },
            new MoveEntry { Label = "CrouchHeavy", Slot = AnimationSlot.CrouchHeavy, MovePath = MoveAssetBuilder.CrouchHeavyAssetPath },
            new MoveEntry { Label = "AirLight", Slot = AnimationSlot.AirLight, MovePath = MoveAssetBuilder.AirLightAssetPath },
            new MoveEntry { Label = "AirMedium", Slot = AnimationSlot.AirMedium, MovePath = MoveAssetBuilder.AirMediumAssetPath },
            new MoveEntry { Label = "AirHeavy", Slot = AnimationSlot.AirHeavy, MovePath = MoveAssetBuilder.AirHeavyAssetPath },
            new MoveEntry { Label = "Projectile", Slot = AnimationSlot.Projectile, MovePath = MoveAssetBuilder.ProjectileAssetPath },
            new MoveEntry { Label = "Rush", Slot = AnimationSlot.Rush, MovePath = MoveAssetBuilder.RushAssetPath },
            new MoveEntry { Label = "AntiAir", Slot = AnimationSlot.AntiAir, MovePath = MoveAssetBuilder.AntiAirAssetPath },
            new MoveEntry { Label = "Super", Slot = AnimationSlot.Super, MovePath = MoveAssetBuilder.SuperAssetPath }
        };

        [MenuItem("GamePK/Calibrate & Rebuild Scenes")]
        public static void CalibrateAndRebuildScenes()
        {
            CalibrateAndLog();
            MenuSceneBuilder.BuildAllScenes();
        }

        [MenuItem("GamePK/Setup 3D Character Pipeline & Calibrate")]
        public static void SetupAndCalibrateAll()
        {
            MixamoImportPostprocessor.ReimportAll();
            AnimationBindingBuilder.Build();
            CalibrateAndLog();
            MenuSceneBuilder.BuildAllScenes();
        }

        [MenuItem("GamePK/Calibrate Attack ImpactTimes")]
        public static void CalibrateAndLog()
        {
            GameObject yBotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MixamoImportPostprocessor.YBotAssetPath);
            FighterAnimationSet animSet = AssetDatabase.LoadAssetAtPath<FighterAnimationSet>(AnimationBindingBuilder.AnimationSetAssetPath);
            if (yBotPrefab == null || animSet == null)
            {
                throw new InvalidOperationException("Y_Bot.fbx or YBotAnimationSet.asset is missing.");
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(yBotPrefab);
            instance.transform.position = Vector3.zero;
            instance.transform.rotation = Quaternion.Euler(0f, CalibrationYawDeg, 0f);

            Animator animator = instance.GetComponentInChildren<Animator>();
            animator.applyRootMotion = false;
            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (rightHand == null)
            {
                UnityEngine.Object.DestroyImmediate(instance);
                throw new InvalidOperationException("RightHand bone not found on Y_Bot Humanoid avatar.");
            }

            HashSet<AnimationBinding> calibratedDirect = new HashSet<AnimationBinding>();
            AnimationMode.StartAnimationMode();
            try
            {
                Debug.Log("[ImpactTimeCalibrator] === 13-Move Calibration Report ===");
                for (int i = 0; i < All13Moves.Length; i++)
                {
                    MoveEntry entry = All13Moves[i];
                    MoveAsset move = AssetDatabase.LoadAssetAtPath<MoveAsset>(entry.MovePath);
                    AnimationBinding direct = animSet.GetDirectBinding(entry.Slot);
                    AnimationBinding resolved = animSet.Resolve(entry.Slot);

                    if (move == null || resolved == null || resolved.Clip == null)
                    {
                        Debug.LogWarning($"[ImpactTimeCalibrator] {entry.Label}: missing move or clip.");
                        continue;
                    }

                    bool isFallback = direct == null || direct.Clip == null;
                    Rect hitbox = BuildHitboxRect(move);

                    // Chỉ tinh chỉnh trực tiếp các binding có clip thật và chưa được tinh chỉnh.
                    if (!isFallback && !calibratedDirect.Contains(resolved))
                    {
                        CalibrateBinding(instance, rightHand, resolved, hitbox, entry.Slot);
                        calibratedDirect.Add(resolved);
                    }

                    // Đo lại khoảng cách kiếm tới hitbox tại đúng ImpactTime.
                    AnimationMode.SampleAnimationClip(instance, resolved.Clip, resolved.ImpactTime);
                    ComputeSwordSegment(rightHand, out Vector3 hilt, out Vector3 tip);
                    float dist = DistanceSegmentToRect(hilt, tip, hitbox);

                    Debug.Log(
                        $"[ImpactTimeCalibrator] {entry.Label} | Clip={resolved.Clip.name} | Fallback={isFallback} | " +
                        $"Start={resolved.StartTime:F3}s | Impact={resolved.ImpactTime:F3}s | End={resolved.EndTime:F3}s | " +
                        $"Hitbox=({hitbox.xMin:F2}..{hitbox.xMax:F2}, Y:{hitbox.yMin:F2}..{hitbox.yMax:F2}) | " +
                        $"SwordTip=({tip.x:F2},{tip.y:F2}) | DistToHitbox={dist:F2}m");
                }
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                UnityEngine.Object.DestroyImmediate(instance);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void CalibrateBinding(
            GameObject instance,
            Transform rightHand,
            AnimationBinding binding,
            Rect hitbox,
            AnimationSlot slot)
        {
            ComputeSuggestedTimings(
                instance,
                rightHand,
                binding.Clip,
                binding.ImpactTime,
                hitbox,
                slot,
                out float start,
                out float impact,
                out float end);

            binding.StartTime = start;
            binding.ImpactTime = impact;
            binding.EndTime = end;
            EditorUtility.SetDirty(binding);
        }

        internal static void ComputeSuggestedTimings(
            GameObject instance,
            Transform rightHand,
            AnimationClip clip,
            float fallbackImpactTime,
            Rect hitbox,
            AnimationSlot slot,
            out float suggestedStart,
            out float suggestedImpact,
            out float suggestedEnd,
            Vector3? swordOffset = null,
            Quaternion? swordRotation = null)
        {
            Vector3 localOffset = swordOffset ?? SwordVisual.HandLocalOffset;
            Quaternion localRotation = swordRotation ?? SwordVisual.HandLocalRotation;
            float len = clip.length;
            int steps = Mathf.Max(20, Mathf.CeilToInt(len * 60f));

            float searchStart = 0.05f * len;
            float searchEnd = 0.90f * len;
            if (slot == AnimationSlot.AirLight || slot == AnimationSlot.AirMedium || slot == AnimationSlot.AirHeavy)
            {
                // AirAttack (Jump Attack 3.78s): đoạn 0.90s..1.45s là lúc đang vung chém trên không, trước khi đáp đất.
                searchStart = 0.24f * len;
                searchEnd = 0.39f * len;
            }
            else if (slot == AnimationSlot.Projectile)
            {
                searchStart = 0.15f * len;
                searchEnd = 0.80f * len;
            }

            float bestTime = fallbackImpactTime;
            float bestScore = float.MaxValue;
            Vector3 prevTip = Vector3.zero;
            bool hasPrev = false;

            for (int s = 0; s <= steps; s++)
            {
                float t = (len * s) / steps;
                AnimationMode.SampleAnimationClip(instance, clip, t);
                ComputeSwordSegment(rightHand, localOffset, localRotation, out Vector3 hilt, out Vector3 tip);

                if (t >= searchStart && t <= searchEnd)
                {
                    float dist = DistanceSegmentToRect(hilt, tip, hitbox);
                    float forwardBonus = -Mathf.Max(0f, tip.x) * 0.18f;
                    float speedBonus = hasPrev ? -Mathf.Min(0.25f, (tip - prevTip).magnitude * 2.0f) : 0f;
                    float score = dist + forwardBonus + speedBonus;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestTime = t;
                    }
                }

                prevTip = tip;
                hasPrev = true;
            }

            // Cắt bớt đoạn thừa dài ở đầu/cuối cho các clip rất dài (AirAttack, Projectile, CrouchHeavy).
            float start = 0f;
            float end = len;
            if (len > 2.4f)
            {
                start = Mathf.Max(0f, bestTime - 0.50f);
                end = Mathf.Min(len, bestTime + 0.70f);
            }
            else
            {
                start = Mathf.Max(0f, bestTime - Mathf.Min(0.55f, bestTime));
                end = Mathf.Min(len, bestTime + Mathf.Min(0.85f, len - bestTime));
            }

            if (bestTime <= start + 0.04f)
            {
                start = Mathf.Max(0f, bestTime - 0.12f);
            }

            if (end <= bestTime + 0.04f)
            {
                end = Mathf.Min(len, bestTime + 0.15f);
            }

            suggestedStart = Round3(start);
            suggestedImpact = Round3(Mathf.Clamp(bestTime, start + 0.02f, end - 0.02f));
            suggestedEnd = Round3(end);
        }

        internal static Rect BuildHitboxRect(MoveAsset move)
        {
            float cx = move.HitboxX * UnitsToMeters;
            float w = move.HitboxWidth * UnitsToMeters;
            float y = move.HitboxY * UnitsToMeters;
            float h = move.HitboxHeight * UnitsToMeters;
            // Đòn trên không có HitboxY âm so với chân đang trên không; đo tương đối ở độ cao nhảy 0.9m.
            if (y < 0f)
            {
                y += 0.9f;
            }

            return new Rect(cx - w * 0.5f, y, w, h);
        }

        internal static void ComputeSwordSegment(Transform rightHand, out Vector3 hilt, out Vector3 tip)
        {
            ComputeSwordSegment(rightHand, SwordVisual.HandLocalOffset, SwordVisual.HandLocalRotation, out hilt, out tip);
        }

        internal static void ComputeSwordSegment(
            Transform rightHand,
            Vector3 localOffset,
            Quaternion localRotation,
            out Vector3 hilt,
            out Vector3 tip)
        {
            hilt = rightHand.TransformPoint(localOffset);
            Quaternion rot = rightHand.rotation * localRotation;
            tip = hilt + (rot * Vector3.up) * (0.04f + SwordVisual.BladeLength);
        }

        internal static float DistanceSegmentToRect(Vector3 a, Vector3 b, Rect rect)
        {
            float minDist = float.MaxValue;
            const int samples = 8;
            for (int i = 0; i <= samples; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, (float)i / samples);
                float dx = p.x < rect.xMin ? rect.xMin - p.x : (p.x > rect.xMax ? p.x - rect.xMax : 0f);
                float dy = p.y < rect.yMin ? rect.yMin - p.y : (p.y > rect.yMax ? p.y - rect.yMax : 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < minDist)
                {
                    minDist = d;
                }
            }

            return minDist;
        }

        private static float Round3(float v) => Mathf.Round(v * 1000f) / 1000f;
    }
}
