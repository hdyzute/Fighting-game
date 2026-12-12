using System;
using System.Collections.Generic;
using System.IO;
using GamePK.Runtime;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    public static class AnimationBindingBuilder
    {
        public const string AnimationDataFolder = "Assets/_Game/Data/Animation";
        public const string AnimationSetAssetPath = AnimationDataFolder + "/YBotAnimationSet.asset";

        private static readonly Dictionary<AnimationSlot, string> SlotToFbxName = new Dictionary<AnimationSlot, string>
        {
            { AnimationSlot.Idle, "Idle" },
            { AnimationSlot.WalkForward, "WalkForward" },
            { AnimationSlot.WalkBack, "WalkBack" },
            { AnimationSlot.CrouchIdle, "CrouchIdle" },
            { AnimationSlot.Jump, "Jump" },
            { AnimationSlot.Land, "Land" },
            { AnimationSlot.AttackLight, "AttackLight" },
            { AnimationSlot.AttackMedium, "AttackMedium" },
            { AnimationSlot.AttackHeavy, "AttackHeavy" },
            { AnimationSlot.CrouchLight, "CrouchLight" },
            { AnimationSlot.CrouchMedium, "CrouchMedium" },
            { AnimationSlot.CrouchHeavy, "CrouchHeavy" },
            { AnimationSlot.AirLight, "AirAttack" },
            { AnimationSlot.AirMedium, "AirAttack" },
            { AnimationSlot.AirHeavy, "AirAttack" },
            { AnimationSlot.Projectile, "Projectile" },
            { AnimationSlot.Rush, "Rush" },
            { AnimationSlot.AntiAir, "AntiAir" },
            { AnimationSlot.Super, "Super" },
            { AnimationSlot.Throw, "Throw" },
            { AnimationSlot.Thrown, "Thrown" },
            { AnimationSlot.Block, "Block" },
            { AnimationSlot.CrouchBlock, "CrouchBlock" },
            { AnimationSlot.HitLight, "HitLight" },
            { AnimationSlot.HitHeavy, "HitHeavy" },
            { AnimationSlot.KnockDown, "KnockDown" },
            { AnimationSlot.GetUp, "GetUp" },
            { AnimationSlot.Victory, "Victory" }
        };

        private static readonly HashSet<AnimationSlot> LoopingSlots = new HashSet<AnimationSlot>
        {
            AnimationSlot.Idle,
            AnimationSlot.WalkForward,
            AnimationSlot.WalkBack,
            AnimationSlot.CrouchIdle,
            AnimationSlot.Block,
            AnimationSlot.CrouchBlock,
            AnimationSlot.Victory
        };

        [MenuItem("GamePK/Build Animation Bindings")]
        public static void Build()
        {
            EnsureFolderExists(AnimationDataFolder);

            Array allSlots = Enum.GetValues(typeof(AnimationSlot));
            List<AnimationBinding> bindings = new List<AnimationBinding>(allSlots.Length);
            bool dirty = false;

            for (int i = 0; i < allSlots.Length; i++)
            {
                AnimationSlot slot = (AnimationSlot)allSlots.GetValue(i);
                AnimationBinding binding = CreateIfMissing(slot, out bool created);
                bindings.Add(binding);
                dirty |= created;
            }

            FighterAnimationSet set = AssetDatabase.LoadAssetAtPath<FighterAnimationSet>(AnimationSetAssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<FighterAnimationSet>();
                AssetDatabase.CreateAsset(set, AnimationSetAssetPath);
            }

            set.Bindings = bindings.ToArray();
            EditorUtility.SetDirty(set);
            dirty = true;

            if (dirty)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log($"[AnimationBindingBuilder] Built {bindings.Count} bindings and updated {AnimationSetAssetPath}.");
        }

        public static string GetBindingAssetPath(AnimationSlot slot)
        {
            return $"{AnimationDataFolder}/{slot}.asset";
        }

        private static AnimationBinding CreateIfMissing(AnimationSlot slot, out bool created)
        {
            string assetPath = GetBindingAssetPath(slot);
            AnimationBinding existing = AssetDatabase.LoadAssetAtPath<AnimationBinding>(assetPath);
            if (existing != null)
            {
                // Nếu trước đó thiếu file .fbx (Clip == null) và nay đã chép file vào, tự gắn clip.
                if (existing.Clip == null)
                {
                    AnimationClip lateClip = LoadMixamoClipForSlot(slot);
                    if (lateClip != null)
                    {
                        ApplyDefaultTimings(existing, slot, lateClip);
                        EditorUtility.SetDirty(existing);
                        created = true;
                        return existing;
                    }
                }

                created = false;
                return existing;
            }

            AnimationBinding binding = ScriptableObject.CreateInstance<AnimationBinding>();
            binding.Slot = slot;
            binding.Loop = LoopingSlots.Contains(slot);

            AnimationClip clip = LoadMixamoClipForSlot(slot);
            if (clip != null)
            {
                ApplyDefaultTimings(binding, slot, clip);
            }

            AssetDatabase.CreateAsset(binding, assetPath);
            created = true;
            return binding;
        }

        private static void ApplyDefaultTimings(AnimationBinding binding, AnimationSlot slot, AnimationClip clip)
        {
            binding.Clip = clip;
            binding.Loop = LoopingSlots.Contains(slot);

            float len = clip.length;
            float start = 0f;
            float end = len;

            switch (slot)
            {
                case AnimationSlot.Land:
                    start = len * 0.62f;
                    end = len * 0.90f;
                    break;
                case AnimationSlot.HitLight:
                    start = 0f;
                    end = Mathf.Min(0.45f, len);
                    break;
                case AnimationSlot.HitHeavy:
                    start = 0f;
                    end = Mathf.Min(0.65f, len);
                    break;
                case AnimationSlot.KnockDown:
                    start = 0f;
                    end = Mathf.Min(1.65f, len);
                    break;
                case AnimationSlot.GetUp:
                    start = Mathf.Min(0.25f, len * 0.1f);
                    end = Mathf.Min(2.35f, len);
                    break;
                case AnimationSlot.Jump:
                    start = Mathf.Min(0.10f, len * 0.1f);
                    end = Mathf.Min(1.50f, len * 0.85f);
                    break;
                case AnimationSlot.AirLight:
                case AnimationSlot.AirMedium:
                case AnimationSlot.AirHeavy:
                    start = len * 0.32f;
                    end = len * 0.68f;
                    break;
                case AnimationSlot.Projectile:
                    start = len * 0.25f;
                    end = len * 0.65f;
                    break;
            }

            binding.StartTime = Round3(start);
            binding.EndTime = Round3(Mathf.Max(start + 0.05f, end));
            binding.ImpactTime = Round3(start + (binding.EndTime - start) * 0.40f);
        }

        private static AnimationClip LoadMixamoClipForSlot(AnimationSlot slot)
        {
            if (!SlotToFbxName.TryGetValue(slot, out string fbxName))
            {
                return null;
            }

            string fbxPath = $"{MixamoImportPostprocessor.MixamoFolder}/{fbxName}.fbx";
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            if (assets == null || assets.Length == 0)
            {
                return null;
            }

            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                {
                    return clip;
                }
            }

            return null;
        }

        private static float Round3(float v) => Mathf.Round(v * 1000f) / 1000f;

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
