using GamePK.Combat;
using GamePK.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GamePK.Tests.EditMode
{
    public sealed class ArenaVisualAndCameraTests
    {
        private const string ArenaScenePath = "Assets/_Game/Scenes/Arena.unity";

        // Test 1
        [Test]
        public void ArenaScene_BothCharacterDriversHaveAnimationSetHumanoidAvatarIdleAnd13Moves()
        {
            Scene scene = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
            Assert.That(scene.IsValid(), Is.True, "Arena.unity should open cleanly");

            CharacterAnimatorDriver[] drivers = Object.FindObjectsByType<CharacterAnimatorDriver>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(drivers.Length, Is.EqualTo(2), "Arena.unity must have exactly 2 CharacterAnimatorDriver instances");

            (MoveKind kind, AttackStance stance, AttackStrength strength)[] all13Moves =
            {
                (MoveKind.Normal, AttackStance.Standing, AttackStrength.Light),
                (MoveKind.Normal, AttackStance.Standing, AttackStrength.Medium),
                (MoveKind.Normal, AttackStance.Standing, AttackStrength.Heavy),
                (MoveKind.Normal, AttackStance.Crouching, AttackStrength.Light),
                (MoveKind.Normal, AttackStance.Crouching, AttackStrength.Medium),
                (MoveKind.Normal, AttackStance.Crouching, AttackStrength.Heavy),
                (MoveKind.Normal, AttackStance.Airborne, AttackStrength.Light),
                (MoveKind.Normal, AttackStance.Airborne, AttackStrength.Medium),
                (MoveKind.Normal, AttackStance.Airborne, AttackStrength.Heavy),
                (MoveKind.SpecialProjectile, AttackStance.Standing, AttackStrength.Medium),
                (MoveKind.SpecialRush, AttackStance.Standing, AttackStrength.Heavy),
                (MoveKind.SpecialAntiAir, AttackStance.Standing, AttackStrength.Heavy),
                (MoveKind.Super, AttackStance.Standing, AttackStrength.Heavy)
            };

            for (int i = 0; i < drivers.Length; i++)
            {
                CharacterAnimatorDriver driver = drivers[i];
                SerializedObject so = new SerializedObject(driver);
                FighterAnimationSet animSet = so.FindProperty("animationSet").objectReferenceValue as FighterAnimationSet;
                Animator animator = so.FindProperty("targetAnimator").objectReferenceValue as Animator;

                Assert.That(animSet, Is.Not.Null, $"{driver.name} must have non-null animationSet");
                Assert.That(animator, Is.Not.Null, $"{driver.name} must have Animator");
                Assert.That(animator.avatar, Is.Not.Null, $"{driver.name} Animator must have Avatar");
                Assert.That(animator.avatar.isHuman, Is.True, $"{driver.name} Avatar must be Humanoid");

                Assert.That(animSet.Resolve(AnimationSlot.Idle)?.Clip, Is.Not.Null, $"{driver.name} missing Idle clip");
                for (int m = 0; m < all13Moves.Length; m++)
                {
                    AnimationSlot slot = AnimationStateResolver.ResolveAttackSlot(all13Moves[m].kind, all13Moves[m].stance, all13Moves[m].strength);
                    Assert.That(animSet.Resolve(slot)?.Clip, Is.Not.Null, $"{driver.name} missing clip for move #{m} ({slot})");
                }
            }
        }

        // Test 2
        [Test]
        public void ArenaCameraMath_CenterLeftEdgeMaxSeparationAndMaxJump_AllFrameCorrectly()
        {
            const float fov = ArenaCameraMath.DefaultFovDeg;
            const float aspect = ArenaCameraMath.DefaultAspect;
            const float edge = ArenaCameraMath.StageVisualHalfWidth;

            // 1. Hai người đứng giữa sàn -> camera ở giữa, chiều cao nhân vật khoảng 40-45% màn hình.
            ArenaCameraPose centerPose = ArenaCameraMath.ComputePose(-1.5f, 0f, 1.5f, 0f, edge, fov, aspect);
            Assert.That(centerPose.Position.x, Is.EqualTo(0f).Within(0.001f));
            ArenaCameraMath.GetFrustumBoundsAtZ0(centerPose, fov, aspect, out _, out _, out float cMinY, out float cMaxY);
            float charRatio = ArenaCameraMath.FighterHeightMeters / (cMaxY - cMinY);
            Assert.That(charRatio, Is.InRange(0.40f, 0.45f), $"Character height ratio was {charRatio:F3}");

            // 2. Hai người dồn sát mép trái -> camera không lộ khoảng trống ngoài mép đài.
            ArenaCameraPose leftPose = ArenaCameraMath.ComputePose(-7.5f, 0f, -6.5f, 0f, edge, fov, aspect);
            ArenaCameraMath.GetFrustumBoundsAtZ0(leftPose, fov, aspect, out float lMinX, out float lMaxX, out _, out _);
            Assert.That(lMinX, Is.GreaterThanOrEqualTo(-edge - 0.01f), "Camera must not expose void past left stage edge");
            Assert.That(-7.5f, Is.GreaterThan(lMinX), "P1 at left corner must remain inside frame");
            Assert.That(-6.5f, Is.LessThan(lMaxX), "P2 near left corner must remain inside frame");

            // 3. Hai người xa nhau tối đa (7 m) -> cả hai nằm trong khung hình kèm dư 0.5 m mỗi bên.
            ArenaCameraPose widePose = ArenaCameraMath.ComputePose(-3.5f, 0f, 3.5f, 0f, edge, fov, aspect);
            ArenaCameraMath.GetFrustumBoundsAtZ0(widePose, fov, aspect, out float wMinX, out float wMaxX, out _, out _);
            Assert.That(wMinX, Is.LessThanOrEqualTo(-3.5f - ArenaCameraMath.HorizontalMarginMeters));
            Assert.That(wMaxX, Is.GreaterThanOrEqualTo(3.5f + ArenaCameraMath.HorizontalMarginMeters));
            Assert.That(wMinX, Is.GreaterThanOrEqualTo(-edge - 0.01f));
            Assert.That(wMaxX, Is.LessThanOrEqualTo(edge + 0.01f));

            // 4. Đỉnh nhảy cao nhất (~1.68 m -> đỉnh đầu 3.48 m) không bị cắt ở mép trên.
            const float peakJumpY = 1.68f;
            const float headTopY = peakJumpY + ArenaCameraMath.FighterHeightMeters;
            ArenaCameraPose jumpPose = ArenaCameraMath.ComputePose(-1.0f, peakJumpY, 1.0f, 0f, edge, fov, aspect);
            ArenaCameraMath.GetFrustumBoundsAtZ0(jumpPose, fov, aspect, out _, out _, out _, out float jMaxY);
            Assert.That(jMaxY, Is.GreaterThanOrEqualTo(headTopY), $"Jump head ({headTopY:F2}m) exceeded top of frame ({jMaxY:F2}m)");
        }

        // Test 3
        [Test]
        public void AutoCaptureConfig_TryParse_HandlesValidDisabledAndMissingDirError()
        {
            // Không có cờ -> tắt, không lỗi.
            bool okNone = AutoCaptureConfig.TryParse(new[] { "GamePK.exe", "-screen-width", "1920" }, out AutoCaptureConfig cfgNone, out string errNone);
            Assert.That(okNone, Is.True);
            Assert.That(cfgNone.Enabled, Is.False);
            Assert.That(errNone, Is.Null);

            // Có cờ và thư mục -> bật đúng thư mục.
            bool okValid = AutoCaptureConfig.TryParse(
                new[] { "GamePK.exe", "-chupanh", @"C:\Dev\GamePK\docs\anh_chup\TASK-017", "-screen-fullscreen", "0" },
                out AutoCaptureConfig cfgValid,
                out string errValid);
            Assert.That(okValid, Is.True);
            Assert.That(cfgValid.Enabled, Is.True);
            Assert.That(cfgValid.OutputDirectory, Is.EqualTo(@"C:\Dev\GamePK\docs\anh_chup\TASK-017"));
            Assert.That(errValid, Is.Null);

            // Có cờ nhưng thiếu thư mục (cuối dòng) -> báo lỗi.
            bool okMissingEnd = AutoCaptureConfig.TryParse(new[] { "GamePK.exe", "-chupanh" }, out AutoCaptureConfig cfgMissingEnd, out string errMissingEnd);
            Assert.That(okMissingEnd, Is.False);
            Assert.That(cfgMissingEnd.Enabled, Is.False);
            Assert.That(errMissingEnd, Is.Not.Null.And.Not.Empty);

            // Có cờ nhưng tiếp theo là cờ khác -> báo lỗi.
            bool okMissingFlag = AutoCaptureConfig.TryParse(new[] { "GamePK.exe", "-chupanh", "-screen-width", "1920" }, out _, out string errMissingFlag);
            Assert.That(okMissingFlag, Is.False);
            Assert.That(errMissingFlag, Is.Not.Null.And.Not.Empty);
        }
    }
}
