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
