using System;
using System.Collections.Generic;
using GamePK.Runtime;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    public static class LangSuongAnimationBuilder
    {
        public const string SwordMixamoFolder = MixamoImportPostprocessor.MixamoFolder + "/Sword";
        public const string LangSuongAnimFolder = AnimationBindingBuilder.AnimationDataFolder + "/LangSuong";
        public const string LangSuongAnimationSetPath = AnimationBindingBuilder.AnimationDataFolder + "/LangSuongAnimationSet.asset";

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
            { AnimationSlot.CrouchLight, "AttackLight" },
            { AnimationSlot.CrouchMedium, "AttackMedium" },
            { AnimationSlot.CrouchHeavy, "CrouchHeavy" },
            { AnimationSlot.AirLight, "AirAttack" },
            { AnimationSlot.AirMedium, "AirAttack" },
            { AnimationSlot.AirHeavy, "AirAttack" },
            { AnimationSlot.Projectile, "Projectile" },
            { AnimationSlot.Rush, "Rush" },
            { AnimationSlot.AntiAir, "AttackHeavy" },
            { AnimationSlot.Super, "Projectile" },
            { AnimationSlot.Throw, "AttackLight" },
            { AnimationSlot.Thrown, "HitHeavy" },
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

        [MenuItem("GamePK/Build LangSuong Animation Set")]
        public static FighterAnimationSet Build()
        {
            ArenaAssetWiring.EnsureFolderExists(AnimationBindingBuilder.AnimationDataFolder);
            ArenaAssetWiring.EnsureFolderExists(LangSuongAnimFolder);

            FighterAnimationSet ybotSet = AssetDatabase.LoadAssetAtPath<FighterAnimationSet>(AnimationBindingBuilder.AnimationSetAssetPath);
            Array allSlots = Enum.GetValues(typeof(AnimationSlot));
            List<AnimationBinding> bindings = new List<AnimationBinding>(allSlots.Length);

            for (int i = 0; i < allSlots.Length; i++)
            {
                AnimationSlot slot = (AnimationSlot)allSlots.GetValue(i);
                AnimationBinding binding = CreateOrUpdateBinding(slot, ybotSet);
                bindings.Add(binding);
            }

            FighterAnimationSet set = AssetDatabase.LoadAssetAtPath<FighterAnimationSet>(LangSuongAnimationSetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<FighterAnimationSet>();
                AssetDatabase.CreateAsset(set, LangSuongAnimationSetPath);
            }

            set.Bindings = bindings.ToArray();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[LangSuongAnimationBuilder] Built {bindings.Count} bindings into {LangSuongAnimationSetPath}.");
            return set;
        }

        public static void ApplyMeasuredImpactTimes(FighterVisualProfile langSuongProfile)
        {
            if (langSuongProfile == null || langSuongProfile.AnimationSet == null)
            {
                return;
            }

            ImpactTimeProfileReport report = ImpactTimeProfileMeasurer.MeasureProfile(langSuongProfile, writeLogReport: true);
            int updated = 0;
            for (int i = 0; i < report.Entries.Count; i++)
            {
                ImpactTimeEntryReport e = report.Entries[i];
                if (e.HasError || e.DistToHitbox > 0.15f)
                {
                    continue;
                }

                // Chỉ ghi đè ImpactTime cho các đòn mặt đất có SuggestedImpact ổn định (<= 10 khung lệch).
                if (Mathf.Abs(e.DeltaSamples60Hz) > 10f)
                {
                    continue;
                }

                AnimationBinding binding = langSuongProfile.AnimationSet.GetDirectBinding(e.Slot);
                if (binding == null)
                {
                    continue;
                }

                binding.StartTime = e.SuggestedStartTime;
                binding.ImpactTime = e.SuggestedImpactTime;
                binding.EndTime = e.SuggestedEndTime;
                EditorUtility.SetDirty(binding);
                updated++;
            }

            if (updated > 0)
            {
                AssetDatabase.SaveAssets();
            }

            Debug.Log($"[LangSuongAnimationBuilder] Applied calibrated ImpactTime to {updated} LangSuong bindings.");
        }

        private static AnimationBinding CreateOrUpdateBinding(AnimationSlot slot, FighterAnimationSet ybotSet)
        {
            string assetPath = $"{LangSuongAnimFolder}/{slot}.asset";
            AnimationBinding binding = AssetDatabase.LoadAssetAtPath<AnimationBinding>(assetPath);
            if (binding == null)
            {
                binding = ScriptableObject.CreateInstance<AnimationBinding>();
                AssetDatabase.CreateAsset(binding, assetPath);
            }

            binding.Slot = slot;
            binding.Loop = LoopingSlots.Contains(slot);

            AnimationClip clip = LoadClipPreferringSwordFolder(slot, out bool fromSwordFolder);
            binding.Clip = clip;

            AnimationBinding ybotRef = ybotSet != null ? ybotSet.Resolve(slot) : null;
            if (clip != null)
            {
                if (ybotRef != null && ybotRef.Clip != null && Mathf.Abs(ybotRef.Clip.length - clip.length) < 0.05f)
                {
                    binding.StartTime = ybotRef.StartTime;
                    binding.EndTime = Mathf.Min(clip.length, ybotRef.EndTime);
                    binding.ImpactTime = Mathf.Clamp(ybotRef.ImpactTime, binding.StartTime, binding.EndTime);
                }
                else
                {
                    binding.StartTime = 0f;
                    binding.EndTime = Mathf.Round(clip.length * 1000f) / 1000f;
                    binding.ImpactTime = Mathf.Round(clip.length * 0.40f * 1000f) / 1000f;
                }
            }

            EditorUtility.SetDirty(binding);
            return binding;
        }

        private static AnimationClip LoadClipPreferringSwordFolder(AnimationSlot slot, out bool fromSwordFolder)
        {
            fromSwordFolder = false;
            if (!SlotToFbxName.TryGetValue(slot, out string fbxName))
            {
                return null;
            }

            string swordPath = $"{SwordMixamoFolder}/{fbxName}.fbx";
            AnimationClip swordClip = LoadFirstClipFromFbx(swordPath);
            if (swordClip != null)
            {
                fromSwordFolder = true;
                return swordClip;
            }

            string basePath = $"{MixamoImportPostprocessor.MixamoFolder}/{fbxName}.fbx";
            return LoadFirstClipFromFbx(basePath);
        }

        private static AnimationClip LoadFirstClipFromFbx(string fbxPath)
        {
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
    }
}
