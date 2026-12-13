using System;
using GamePK.EditorTools;
using GamePK.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GamePK.Tests.EditMode
{
    public sealed class FighterVisualProfileTests
    {
        [Test]
        public void DefaultYBotProfiles_BothValidWithDistinctMaterials_AndRerunDoesNotDuplicateOrOverwrite()
        {
            FighterVisualProfile p1 = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP1ProfilePath);
            FighterVisualProfile p2 = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP2ProfilePath);

            Assert.That(p1, Is.Not.Null, "YBot_P1.asset must exist");
            Assert.That(p2, Is.Not.Null, "YBot_P2.asset must exist");
            Assert.That(p1.Validate("P1", out string err1), Is.True, err1);
            Assert.That(p2.Validate("P2", out string err2), Is.True, err2);
            Assert.That(p1.DisplayScale, Is.EqualTo(1f).Within(0.001f));
            Assert.That(p2.DisplayScale, Is.EqualTo(1f).Within(0.001f));
            Assert.That(p1.BodyMaterial, Is.Not.Null);
            Assert.That(p2.BodyMaterial, Is.Not.Null);
            Assert.That(p1.JointsMaterial, Is.Not.Null);
            Assert.That(p2.JointsMaterial, Is.Not.Null);
            Assert.That(p1.BodyMaterial, Is.Not.SameAs(p2.BodyMaterial), "P1 and P2 must keep distinct body materials");
            Assert.That(p1.JointsMaterial, Is.Not.SameAs(p2.JointsMaterial), "P1 and P2 must keep distinct joints materials");

            // Thử tạo lại trên một đường dẫn tạm để kiểm chứng không ghi đè lựa chọn đã chỉnh và không tạo bản trùng.
            const string tempPath = FighterVisualBuilder.ProfilesFolder + "/__TempIdempotencyProfile.asset";
            try
            {
                FighterVisualProfile first = FighterVisualBuilder.LoadOrCreateProfile(
                    tempPath, p1.ModelPrefab, p1.AnimationSet, 1f, p1.BodyMaterial, p1.JointsMaterial);
                first.Configure(p1.ModelPrefab, p1.AnimationSet, 1.25f, p2.BodyMaterial, p1.JointsMaterial);

                FighterVisualProfile second = FighterVisualBuilder.LoadOrCreateProfile(
                    tempPath, p1.ModelPrefab, p1.AnimationSet, 1f, p1.BodyMaterial, p1.JointsMaterial);

                Assert.That(second, Is.SameAs(first));
                Assert.That(second.DisplayScale, Is.EqualTo(1.25f).Within(0.001f));
                Assert.That(second.BodyMaterial, Is.SameAs(p2.BodyMaterial));
            }
            finally
            {
                AssetDatabase.DeleteAsset(tempPath);
            }
        }

        [Test]
        public void SwappingP1Profile_UpdatesOnlyP1AndDoesNotAffectP2()
        {
            FighterVisualProfile p1Default = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP1ProfilePath);
            FighterVisualProfile p2Default = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP2ProfilePath);
            Assert.That(p1Default, Is.Not.Null);
            Assert.That(p2Default, Is.Not.Null);

            Material tempBodyMat = new Material(p1Default.BodyMaterial) { name = "TempCustomP1Body" };
            FighterVisualProfile tempP1Profile = ScriptableObject.CreateInstance<FighterVisualProfile>();
            tempP1Profile.name = "TempCustomP1Profile";
            tempP1Profile.Configure(p1Default.ModelPrefab, p1Default.AnimationSet, 1.15f, tempBodyMat, p1Default.JointsMaterial);

            CharacterAnimatorDriver p1Driver = null;
            CharacterAnimatorDriver p2Driver = null;
            try
            {
                p1Driver = FighterVisualBuilder.CreateFighterModel("TempP1", "P1", new Vector3(-2f, 0f, 0f), 105f, tempP1Profile);
                p2Driver = FighterVisualBuilder.CreateFighterModel("TempP2", "P2", new Vector3(2f, 0f, 0f), -105f, p2Default);

                Assert.That(p1Driver.transform.localScale, Is.EqualTo(Vector3.one * 1.15f));
                Assert.That(p2Driver.transform.localScale, Is.EqualTo(Vector3.one));

                bool p1HasTempMat = HasBodyMaterial(p1Driver.gameObject, tempBodyMat);
                bool p2HasOriginalMat = HasBodyMaterial(p2Driver.gameObject, p2Default.BodyMaterial);
                bool p2HasTempMat = HasBodyMaterial(p2Driver.gameObject, tempBodyMat);

                Assert.That(p1HasTempMat, Is.True, "P1 should use its swapped temporary body material");
                Assert.That(p2HasOriginalMat, Is.True, "P2 must keep its original P2 body material");
                Assert.That(p2HasTempMat, Is.False, "Swapping P1 must not affect P2 materials");
            }
            finally
            {
                if (p1Driver != null) UnityEngine.Object.DestroyImmediate(p1Driver.gameObject);
                if (p2Driver != null) UnityEngine.Object.DestroyImmediate(p2Driver.gameObject);
                UnityEngine.Object.DestroyImmediate(tempP1Profile);
                UnityEngine.Object.DestroyImmediate(tempBodyMat);
            }
        }

        [Test]
        public void MissingModelOrAnimationData_ReportsClearSideSpecificError()
        {
            FighterVisualProfile validP1 = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP1ProfilePath);
            Assert.That(validP1, Is.Not.Null);

            FighterVisualProfile missingModelP1 = ScriptableObject.CreateInstance<FighterVisualProfile>();
            missingModelP1.name = "MissingModelP1";
            missingModelP1.Configure(null, validP1.AnimationSet, 1f, validP1.BodyMaterial, validP1.JointsMaterial);

            GameObject nonHumanoidGo = new GameObject("NonHumanoidDummy");
            FighterVisualProfile nonHumanoidP2 = ScriptableObject.CreateInstance<FighterVisualProfile>();
            nonHumanoidP2.name = "NonHumanoidP2";
            nonHumanoidP2.Configure(nonHumanoidGo, validP1.AnimationSet, 1f, validP1.BodyMaterial, validP1.JointsMaterial);

            FighterAnimationSet emptySet = ScriptableObject.CreateInstance<FighterAnimationSet>();
            emptySet.name = "EmptyAnimSet";
            FighterVisualProfile missingIdleP2 = ScriptableObject.CreateInstance<FighterVisualProfile>();
            missingIdleP2.name = "MissingIdleP2";
            missingIdleP2.Configure(validP1.ModelPrefab, emptySet, 1f, validP1.BodyMaterial, validP1.JointsMaterial);

            try
            {
                Assert.That(missingModelP1.Validate("P1", out string errModel), Is.False);
                Assert.That(errModel, Does.Contain("P1"));
                Assert.That(errModel, Does.Contain("ModelPrefab"));

                InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() =>
                    FighterVisualBuilder.CreateFighterModel("BadP1", "P1", Vector3.zero, 105f, missingModelP1));
                Assert.That(ex.Message, Does.Contain("P1"));

                Assert.That(nonHumanoidP2.Validate("P2", out string errAnim), Is.False);
                Assert.That(errAnim, Does.Contain("P2"));
                Assert.That(errAnim, Does.Contain("Animator"));

                Assert.That(missingIdleP2.Validate("P2", out string errIdle), Is.False);
                Assert.That(errIdle, Does.Contain("P2"));
                Assert.That(errIdle, Does.Contain("Idle"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(missingModelP1);
                UnityEngine.Object.DestroyImmediate(nonHumanoidP2);
                UnityEngine.Object.DestroyImmediate(nonHumanoidGo);
                UnityEngine.Object.DestroyImmediate(missingIdleP2);
                UnityEngine.Object.DestroyImmediate(emptySet);
            }
        }

        private static bool HasBodyMaterial(GameObject root, Material expected)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r != null && r.name.IndexOf("Joints", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    if (r.sharedMaterial == expected)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
