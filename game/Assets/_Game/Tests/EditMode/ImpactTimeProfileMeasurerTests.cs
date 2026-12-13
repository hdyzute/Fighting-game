using System;
using System.Collections.Generic;
using System.IO;
using GamePK.EditorTools;
using GamePK.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GamePK.Tests.EditMode
{
    public sealed class ImpactTimeProfileMeasurerTests
    {
        [Test]
        public void MeasureProfile_DefaultYBotProfile_Repeatable13Entries_PreservesSharedBindingsAndCleansUp()
        {
            FighterVisualProfile p1 = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP1ProfilePath);
            FighterVisualProfile p2 = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP2ProfilePath);
            Assert.That(p1, Is.Not.Null);
            Assert.That(p2, Is.Not.Null);

            Dictionary<AnimationSlot, (float s, float i, float e)> p1Before = SnapshotBindings(p1.AnimationSet);
            Dictionary<AnimationSlot, (float s, float i, float e)> p2Before = SnapshotBindings(p2.AnimationSet);
            int rootCountBefore = SceneManager.GetActiveScene().rootCount;

            ImpactTimeProfileReport run1 = ImpactTimeProfileMeasurer.MeasureProfile(p1, writeLogReport: true);
            ImpactTimeProfileReport run2 = ImpactTimeProfileMeasurer.MeasureProfile(p1, writeLogReport: true);

            Assert.That(run1.MeasuredScale, Is.EqualTo(1f).Within(0.001f));
            Assert.That(run2.MeasuredScale, Is.EqualTo(1f).Within(0.001f));
            Assert.That(run1.Entries.Count, Is.EqualTo(13));
            Assert.That(run2.Entries.Count, Is.EqualTo(13));

            for (int i = 0; i < 13; i++)
            {
                ImpactTimeEntryReport a = run1.Entries[i];
                ImpactTimeEntryReport b = run2.Entries[i];
                Assert.That(a.HasError, Is.False, $"Entry {a.Label} error: {a.Reason}");
                Assert.That(b.ClipName, Is.EqualTo(a.ClipName));
                Assert.That(b.IsFallback, Is.EqualTo(a.IsFallback));
                Assert.That(b.OldImpactTime, Is.EqualTo(a.OldImpactTime).Within(0.0001f));
                Assert.That(b.SuggestedImpactTime, Is.EqualTo(a.SuggestedImpactTime).Within(0.0001f));
                Assert.That(b.DeltaSamples60Hz, Is.EqualTo(a.DeltaSamples60Hz).Within(0.0001f));
                Assert.That(b.DistToHitbox, Is.EqualTo(a.DistToHitbox).Within(0.0001f));
            }

            Assert.That(File.Exists(run1.ReportFilePath), Is.True, "Report file must be written under game/Logs/");
            AssertBindingsUnchanged(p1.AnimationSet, p1Before, "P1");
            AssertBindingsUnchanged(p2.AnimationSet, p2Before, "P2");
            Assert.That(AnimationMode.InAnimationMode(), Is.False, "AnimationMode must be stopped after measuring");
            Assert.That(SceneManager.GetActiveScene().rootCount, Is.EqualTo(rootCountBefore), "No temporary GameObjects left in scene");
        }

        [Test]
        public void MeasureProfile_TempScaled115Profile_UsesActualScale115_Repeatable_AndPreservesSharedBindings()
        {
            FighterVisualProfile p1 = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP1ProfilePath);
            FighterVisualProfile p2 = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP2ProfilePath);
            Assert.That(p1, Is.Not.Null);
            Assert.That(p2, Is.Not.Null);

            Dictionary<AnimationSlot, (float s, float i, float e)> p1Before = SnapshotBindings(p1.AnimationSet);
            Dictionary<AnimationSlot, (float s, float i, float e)> p2Before = SnapshotBindings(p2.AnimationSet);
            int rootCountBefore = SceneManager.GetActiveScene().rootCount;

            FighterVisualProfile tempScaled = ScriptableObject.CreateInstance<FighterVisualProfile>();
            tempScaled.name = "TempYBot_Scale115";
            tempScaled.Configure(p1.ModelPrefab, p1.AnimationSet, 1.15f, p1.BodyMaterial, p1.JointsMaterial);

            try
            {
                ImpactTimeProfileReport run1 = ImpactTimeProfileMeasurer.MeasureProfile(tempScaled, writeLogReport: true);
                ImpactTimeProfileReport run2 = ImpactTimeProfileMeasurer.MeasureProfile(tempScaled, writeLogReport: true);

                Assert.That(run1.MeasuredScale, Is.EqualTo(1.15f).Within(0.001f));
                Assert.That(run2.MeasuredScale, Is.EqualTo(1.15f).Within(0.001f));
                Assert.That(run1.Entries.Count, Is.EqualTo(13));
                Assert.That(run2.Entries.Count, Is.EqualTo(13));

                for (int i = 0; i < 13; i++)
                {
                    Assert.That(run1.Entries[i].HasError, Is.False, $"Entry {run1.Entries[i].Label} error: {run1.Entries[i].Reason}");
                    Assert.That(run2.Entries[i].SuggestedImpactTime, Is.EqualTo(run1.Entries[i].SuggestedImpactTime).Within(0.0001f));
                    Assert.That(run2.Entries[i].DeltaSamples60Hz, Is.EqualTo(run1.Entries[i].DeltaSamples60Hz).Within(0.0001f));
                }

                Assert.That(File.Exists(run1.ReportFilePath), Is.True, "Scaled profile report must be written under game/Logs/");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempScaled);
            }

            AssertBindingsUnchanged(p1.AnimationSet, p1Before, "P1");
            AssertBindingsUnchanged(p2.AnimationSet, p2Before, "P2");
            Assert.That(AnimationMode.InAnimationMode(), Is.False, "AnimationMode must be stopped");
            Assert.That(SceneManager.GetActiveScene().rootCount, Is.EqualTo(rootCountBefore), "No temporary GameObjects left in scene");
        }

        [Test]
        public void MeasureProfile_MissingModel_ThrowsClearErrorWithProfileName_AndCleansUp()
        {
            FighterVisualProfile validP1 = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP1ProfilePath);
            Assert.That(validP1, Is.Not.Null);
            int rootCountBefore = SceneManager.GetActiveScene().rootCount;

            FighterVisualProfile broken = ScriptableObject.CreateInstance<FighterVisualProfile>();
            broken.name = "BrokenProfile_NoModel";
            broken.Configure(null, validP1.AnimationSet, 1f, validP1.BodyMaterial, validP1.JointsMaterial);

            try
            {
                InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() =>
                    ImpactTimeProfileMeasurer.MeasureProfile(broken, writeLogReport: false));
                Assert.That(ex.Message, Does.Contain("BrokenProfile_NoModel"));
                Assert.That(ex.Message, Does.Contain("ModelPrefab"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(broken);
            }

            Assert.That(AnimationMode.InAnimationMode(), Is.False, "AnimationMode must remain stopped after error");
            Assert.That(SceneManager.GetActiveScene().rootCount, Is.EqualTo(rootCountBefore), "No temporary GameObjects left after error");
        }

        private static Dictionary<AnimationSlot, (float s, float i, float e)> SnapshotBindings(FighterAnimationSet set)
        {
            Dictionary<AnimationSlot, (float s, float i, float e)> map = new Dictionary<AnimationSlot, (float s, float i, float e)>();
            if (set == null || set.Bindings == null) return map;

            for (int i = 0; i < set.Bindings.Length; i++)
            {
                AnimationBinding b = set.Bindings[i];
                if (b != null)
                {
                    map[b.Slot] = (b.StartTime, b.ImpactTime, b.EndTime);
                }
            }

            return map;
        }

        private static void AssertBindingsUnchanged(
            FighterAnimationSet set,
            Dictionary<AnimationSlot, (float s, float i, float e)> expected,
            string label)
        {
            for (int i = 0; i < set.Bindings.Length; i++)
            {
                AnimationBinding b = set.Bindings[i];
                if (b == null || !expected.TryGetValue(b.Slot, out var orig)) continue;
                Assert.That(b.StartTime, Is.EqualTo(orig.s).Within(0.0001f), $"{label} {b.Slot} StartTime mutated");
                Assert.That(b.ImpactTime, Is.EqualTo(orig.i).Within(0.0001f), $"{label} {b.Slot} ImpactTime mutated");
                Assert.That(b.EndTime, Is.EqualTo(orig.e).Within(0.0001f), $"{label} {b.Slot} EndTime mutated");
            }
        }
    }
}
