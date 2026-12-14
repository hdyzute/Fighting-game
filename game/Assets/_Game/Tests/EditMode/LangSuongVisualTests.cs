using GamePK.EditorTools;
using GamePK.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GamePK.Tests.EditMode
{
    public sealed class LangSuongVisualTests
    {
        [Test]
        public void LangSuongProfile_IsValidHumanoidWithRightHandAndTargetHeight()
        {
            FighterVisualProfile profile = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.LangSuongProfilePath);
            Assert.IsNotNull(profile, $"Missing LangSuong profile at {FighterVisualBuilder.LangSuongProfilePath}.");
            Assert.IsTrue(profile.Validate("P1", out string error), error);
            Assert.IsNotNull(profile.ModelPrefab, "LangSuong ModelPrefab must not be null.");
            Assert.IsTrue(profile.EnableSpringBones, "LangSuong profile should enable spring bones.");

            CharacterAnimatorDriver driver = FighterVisualBuilder.CreateFighterModel(
                "TestLangSuong",
                "P1",
                Vector3.zero,
                0f,
                profile);

            try
            {
                Animator animator = driver.GetComponentInChildren<Animator>(true);
                Assert.IsNotNull(animator, "LangSuong instance must have an Animator.");
                Assert.IsNotNull(animator.avatar, "LangSuong Animator must have an Avatar.");
                Assert.IsTrue(animator.avatar.isHuman, "LangSuong Avatar must be Humanoid.");

                Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                Assert.IsNotNull(rightHand, "LangSuong must have HumanBodyBones.RightHand.");

                float measuredHeight = FighterVisualBuilder.MeasureInstanceHeight(driver.gameObject);
                Assert.That(
                    measuredHeight,
                    Is.EqualTo(profile.TargetHeightMeters).Within(0.02f),
                    $"LangSuong scaled height {measuredHeight:F3}m must match TargetHeightMeters {profile.TargetHeightMeters:F3}m within 2cm.");
            }
            finally
            {
                Object.DestroyImmediate(driver.gameObject);
            }
        }

        [Test]
        public void LangSuongMaterials_UseTexturedCelShader_HaveFlashAmount_AndZeroOutlineOnFaceAndEyes()
        {
            FighterVisualProfile profile = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.LangSuongProfilePath);
            Assert.IsNotNull(profile, $"Missing LangSuong profile at {FighterVisualBuilder.LangSuongProfilePath}.");
            Assert.IsNotNull(profile.MaterialOverrides, "LangSuong profile must have converted material overrides.");
            Assert.Greater(profile.MaterialOverrides.Length, 0, "LangSuong must have at least one converted material.");

            CharacterAnimatorDriver driver = FighterVisualBuilder.CreateFighterModel(
                "TestLangSuongMaterials",
                "P1",
                Vector3.zero,
                0f,
                profile);

            try
            {
                Renderer[] renderers = driver.GetComponentsInChildren<Renderer>(true);
                int checkedMaterials = 0;
                int faceOrEyeCount = 0;
                int outlinedHairOrClothesCount = 0;

                for (int i = 0; i < renderers.Length; i++)
                {
                    Material[] mats = renderers[i].sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material mat = mats[m];
                        Assert.IsNotNull(mat, $"Null material on renderer '{renderers[i].name}'.");
                        Assert.IsNotNull(mat.shader, $"Null shader on material '{mat.name}'.");
                        Assert.IsTrue(mat.shader.isSupported, $"Unsupported shader '{mat.shader.name}' on material '{mat.name}'.");
                        Assert.AreNotEqual("Hidden/InternalErrorShader", mat.shader.name, $"Error shader on material '{mat.name}'.");
                        Assert.AreEqual(
                            VrmMaterialConverter.TexturedCelShaderName,
                            mat.shader.name,
                            $"Material '{mat.name}' must use shader '{VrmMaterialConverter.TexturedCelShaderName}'.");
                        Assert.IsTrue(mat.HasProperty("_FlashAmount"), $"Material '{mat.name}' missing _FlashAmount.");
                        Assert.IsTrue(mat.HasProperty("_OutlineWidth"), $"Material '{mat.name}' missing _OutlineWidth.");

                        float outlineWidth = mat.GetFloat("_OutlineWidth");
                        if (VrmMaterialConverter.IsFaceOrEyeMaterialName(mat.name))
                        {
                            faceOrEyeCount++;
                            Assert.AreEqual(0f, outlineWidth, 1e-5f, $"Face/eye material '{mat.name}' must have _OutlineWidth == 0.");
                        }
                        else if (outlineWidth > 0f)
                        {
                            outlinedHairOrClothesCount++;
                        }

                        checkedMaterials++;
                    }
                }

                Assert.Greater(checkedMaterials, 0, "Expected at least one material on LangSuong.");
                Assert.Greater(faceOrEyeCount, 0, "Expected face/eye materials on LangSuong.");
                Assert.Greater(outlinedHairOrClothesCount, 0, "Expected hair/clothes materials with outline > 0.");
            }
            finally
            {
                Object.DestroyImmediate(driver.gameObject);
            }
        }

        [Test]
        public void LangSuongSwordDirection_MatchesYBotWithin25Degrees_InIdleAndHeavyActiveStart()
        {
            FighterVisualProfile ybotProfile = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP1ProfilePath);
            FighterVisualProfile lsProfile = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.LangSuongProfilePath);
            Assert.IsNotNull(ybotProfile, "Missing YBot_P1 profile.");
            Assert.IsNotNull(lsProfile, "Missing LangSuong profile.");
            Assert.IsTrue(lsProfile.UseJianSword, "LangSuong profile should enable Jian sword.");

            CharacterAnimatorDriver ybot = FighterVisualBuilder.CreateFighterModel("TestSwordYBot", "P1", Vector3.zero, 105f, ybotProfile);
            CharacterAnimatorDriver ls = FighterVisualBuilder.CreateFighterModel("TestSwordLS", "P1", Vector3.zero, 105f, lsProfile);

            bool startedAnimMode = false;
            try
            {
                Transform yHand = ybot.GetComponentInChildren<Animator>(true).GetBoneTransform(HumanBodyBones.RightHand);
                Transform lHand = ls.GetComponentInChildren<Animator>(true).GetBoneTransform(HumanBodyBones.RightHand);
                Assert.IsNotNull(yHand);
                Assert.IsNotNull(lHand);

                AnimationClip idleClip = ybotProfile.AnimationSet.Resolve(AnimationSlot.Idle).Clip;
                AnimationBinding heavyBinding = ybotProfile.AnimationSet.Resolve(AnimationSlot.AttackHeavy);
                Assert.IsNotNull(idleClip);
                Assert.IsNotNull(heavyBinding?.Clip);

                if (!AnimationMode.InAnimationMode())
                {
                    AnimationMode.StartAnimationMode();
                    startedAnimMode = true;
                }

                // 1. Tư thế đứng thủ (Idle)
                AnimationMode.SampleAnimationClip(ybot.gameObject, idleClip, 0f);
                AnimationMode.SampleAnimationClip(ls.gameObject, idleClip, 0f);
                float idleAngle = ComputeBladeAngleDeg(yHand, ybotProfile, lHand, lsProfile);
                Assert.LessOrEqual(idleAngle, 25f, $"Idle sword blade direction diverged by {idleAngle:F2} deg (> 25 deg).");

                // 2. Đúng khung ActiveStartTick (ImpactTime) của đòn Heavy
                AnimationMode.SampleAnimationClip(ybot.gameObject, heavyBinding.Clip, heavyBinding.ImpactTime);
                AnimationMode.SampleAnimationClip(ls.gameObject, heavyBinding.Clip, heavyBinding.ImpactTime);
                float heavyAngle = ComputeBladeAngleDeg(yHand, ybotProfile, lHand, lsProfile);
                Assert.LessOrEqual(heavyAngle, 25f, $"Heavy ActiveStart sword blade direction diverged by {heavyAngle:F2} deg (> 25 deg).");
            }
            finally
            {
                if (startedAnimMode && AnimationMode.InAnimationMode())
                {
                    AnimationMode.StopAnimationMode();
                }

                Object.DestroyImmediate(ybot.gameObject);
                Object.DestroyImmediate(ls.gameObject);
            }
        }

        private static float ComputeBladeAngleDeg(
            Transform yHand,
            FighterVisualProfile yProfile,
            Transform lHand,
            FighterVisualProfile lProfile)
        {
            ImpactTimeCalibrator.ComputeSwordSegment(yHand, yProfile.SwordLocalOffset, yProfile.SwordLocalRotation, out Vector3 yHilt, out Vector3 yTip);
            ImpactTimeCalibrator.ComputeSwordSegment(lHand, lProfile.SwordLocalOffset, lProfile.SwordLocalRotation, out Vector3 lHilt, out Vector3 lTip);
            Vector3 yDir = (yTip - yHilt).normalized;
            Vector3 lDir = (lTip - lHilt).normalized;
            return Vector3.Angle(yDir, lDir);
        }

        [Test]
        public void LangSuongAnimationSet_HasNoEmptySlots_AndYBotP2KeepsOldSet()
        {
            FighterVisualProfile lsProfile = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.LangSuongProfilePath);
            FighterVisualProfile p2Profile = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP2ProfilePath);
            FighterAnimationSet ybotSet = AssetDatabase.LoadAssetAtPath<FighterAnimationSet>(AnimationBindingBuilder.AnimationSetAssetPath);
            FighterAnimationSet lsSet = AssetDatabase.LoadAssetAtPath<FighterAnimationSet>(LangSuongAnimationBuilder.LangSuongAnimationSetPath);

            Assert.IsNotNull(lsProfile);
            Assert.IsNotNull(p2Profile);
            Assert.IsNotNull(ybotSet);
            Assert.IsNotNull(lsSet);

            Assert.AreSame(lsSet, lsProfile.AnimationSet, "LangSuong.asset must point to LangSuongAnimationSet.");
            Assert.AreSame(ybotSet, p2Profile.AnimationSet, "YBot_P2.asset must keep YBotAnimationSet.");
            Assert.IsTrue(lsProfile.EnableSwordFinger, "LangSuong.asset should enable left-hand SwordFinger.");
            Assert.IsFalse(p2Profile.EnableSwordFinger, "YBot_P2.asset should not enable SwordFinger.");

            System.Array allSlots = System.Enum.GetValues(typeof(AnimationSlot));
            for (int i = 0; i < allSlots.Length; i++)
            {
                AnimationSlot slot = (AnimationSlot)allSlots.GetValue(i);
                AnimationBinding direct = lsSet.GetDirectBinding(slot);
                Assert.IsNotNull(direct, $"LangSuongAnimationSet missing binding for {slot}.");
                Assert.IsNotNull(direct.Clip, $"LangSuongAnimationSet has null clip for {slot}.");
            }
        }

        [Test]
        public void PixelModeController_HasPixelFlag_DetectsFlagCaseInsensitively()
        {
            Assert.IsFalse(PixelModeController.HasPixelFlag(new[] { "GamePK.exe", "-chupanh", "out" }));
            Assert.IsTrue(PixelModeController.HasPixelFlag(new[] { "GamePK.exe", "-pixel" }));
            Assert.IsTrue(PixelModeController.HasPixelFlag(new[] { "GamePK.exe", "-chupanh", "out", "-PIXEL" }));
        }

        [Test]
        public void YBotP2Profile_BuildsSameScaleAndCelMaterialsAsBefore()
        {
            FighterVisualProfile p2 = AssetDatabase.LoadAssetAtPath<FighterVisualProfile>(FighterVisualBuilder.DefaultP2ProfilePath);
            Assert.IsNotNull(p2, $"Missing YBot_P2 profile at {FighterVisualBuilder.DefaultP2ProfilePath}.");
            Assert.IsTrue(p2.Validate("P2", out string error), error);
            Assert.AreEqual(1f, p2.DisplayScale, 1e-4f, "YBot_P2 DisplayScale must remain 1.0.");

            CharacterAnimatorDriver driver = FighterVisualBuilder.CreateFighterModel(
                "TestYBotP2",
                "P2",
                Vector3.zero,
                -105f,
                p2);

            try
            {
                Assert.AreEqual(Vector3.one, driver.transform.localScale, "YBot_P2 localScale must be (1,1,1).");
                Renderer[] renderers = driver.GetComponentsInChildren<Renderer>(true);
                Assert.Greater(renderers.Length, 0);

                for (int i = 0; i < renderers.Length; i++)
                {
                    Material[] mats = renderers[i].sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material mat = mats[m];
                        Assert.IsNotNull(mat);
                        Assert.AreEqual("GamePK/CelCharacter", mat.shader.name, $"YBot_P2 material '{mat.name}' must keep GamePK/CelCharacter.");
                        Assert.IsTrue(mat.HasProperty("_FlashAmount"));
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(driver.gameObject);
            }
        }
    }
}
