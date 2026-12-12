using System;
using System.Collections.Generic;
using GamePK.Combat;
using GamePK.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GamePK.Tests.EditMode
{
    public sealed class AnimationPipelineTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdObjects.Count; i++)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        private AnimationBinding CreateBinding(AnimationSlot slot, string clipName, float start = 0.1f, float impact = 0.5f, float end = 1.2f)
        {
            AnimationClip clip = new AnimationClip { name = clipName };
            _createdObjects.Add(clip);

            AnimationBinding binding = ScriptableObject.CreateInstance<AnimationBinding>();
            binding.Slot = slot;
            binding.Clip = clip;
            binding.StartTime = start;
            binding.ImpactTime = impact;
            binding.EndTime = end;
            _createdObjects.Add(binding);
            return binding;
        }

        private static MoveData[] CreateAll13MoveData()
        {
            return new[]
            {
                new MoveData(4, 3, 7, 300, 13, 7, 450, new Box(350, 1200, 500, 300), HitLevel.Mid, 11, 5, 500),
                new MoveData(7, 4, 12, 600, 18, 9, 600, new Box(450, 1000, 600, 350), HitLevel.Mid, 14, 7, 700),
                new MoveData(11, 4, 20, 1000, 25, 11, 900, new Box(550, 900, 700, 400), HitLevel.Mid, 17, 9, 300),
                new MoveData(4, 3, 7, 250, 13, 7, 400, new Box(400, 100, 500, 250), HitLevel.Low, 11, 5, 450),
                new MoveData(7, 4, 13, 550, 18, 9, 550, new Box(500, 50, 700, 250), HitLevel.Low, 13, 7, 650),
                new MoveData(10, 3, 24, 900, 0, 11, 600, new Box(550, 0, 800, 250), HitLevel.Low, 18, 9, 400, knockdown: true),
                new MoveData(4, 6, 8, 300, 14, 7, 300, new Box(300, -100, 500, 400), HitLevel.High, 12, 5, 400),
                new MoveData(6, 5, 12, 550, 18, 9, 350, new Box(150, -300, 700, 450), HitLevel.High, 15, 7, 500),
                new MoveData(9, 5, 14, 850, 21, 11, 400, new Box(450, -350, 700, 500), HitLevel.High, 18, 9, 600),
                new MoveData(12, 1, 32, 600, 20, 8, 400, new Box(500, 900, 400, 400), HitLevel.Mid, 18, 6, 500,
                    projectileSpawnTick: 12, projectileSpawnOffsetX: 500, projectileSpawnY: 900, projectileWidth: 400, projectileHeight: 400, projectileSpeed: 90),
                new MoveData(14, 4, 22, 800, 0, 11, 700, new Box(400, 700, 600, 500), HitLevel.Mid, 16, 9, 300,
                    knockdown: true, forwardSpeed: 100, forwardStartTick: 3, forwardEndTick: 17),
                new MoveData(4, 8, 30, 1000, 0, 12, 500, new Box(300, 600, 500, 1400), HitLevel.Mid, 15, 8, 600,
                    knockdown: true, invulnerableTicks: 6),
                new MoveData(4, 12, 40, 2500, 0, 20, 1000, new Box(1650, 500, 2700, 900), HitLevel.Mid, 30, 12, 1200,
                    knockdown: true, invulnerableTicks: 8)
            };
        }

        // Test 1
        [Test]
        public void AnimationTimeMapper_All13Moves_HitsKeyTimesAndIsMonotonic()
        {
            MoveData[] moves = CreateAll13MoveData();
            Assert.That(moves.Length, Is.EqualTo(13));

            const float start = 0.15f;
            const float impact = 0.52f;
            const float end = 1.35f;

            for (int m = 0; m < moves.Length; m++)
            {
                MoveData move = moves[m];

                float t1 = AnimationTimeMapper.MapAttackTime(1, move.ActiveStartTick, move.TotalTicks, start, impact, end);
                float tActive = AnimationTimeMapper.MapAttackTime(move.ActiveStartTick, move.ActiveStartTick, move.TotalTicks, start, impact, end);
                float tEnd = AnimationTimeMapper.MapAttackTime(move.TotalTicks, move.ActiveStartTick, move.TotalTicks, start, impact, end);

                Assert.That(t1, Is.EqualTo(start).Within(0.0001f), $"Move #{m} tick 1");
                Assert.That(tActive, Is.EqualTo(impact).Within(0.0001f), $"Move #{m} ActiveStartTick");
                Assert.That(tEnd, Is.EqualTo(end).Within(0.0001f), $"Move #{m} TotalTicks");

                float prev = -1f;
                for (int tick = 1; tick <= move.TotalTicks; tick++)
                {
                    float current = AnimationTimeMapper.MapAttackTime(tick, move.ActiveStartTick, move.TotalTicks, start, impact, end);
                    Assert.That(current, Is.GreaterThanOrEqualTo(prev), $"Move #{m} decreased at tick {tick}");
                    prev = current;
                }
            }
        }

        // Test 2
        [Test]
        public void LoopClipTime_WrapsCorrectlyAfter1_2_10CyclesAndNeverNegative()
        {
            const float start = 0.2f;
            const float end = 1.7f;
            const float duration = end - start; // 1.5s

            Assert.That(AnimationTimeMapper.MapLoopTime(0.35f, start, end), Is.EqualTo(0.55f).Within(0.0001f));
            Assert.That(AnimationTimeMapper.MapLoopTime(duration + 0.35f, start, end), Is.EqualTo(0.55f).Within(0.0001f));
            Assert.That(AnimationTimeMapper.MapLoopTime(2f * duration + 0.35f, start, end), Is.EqualTo(0.55f).Within(0.0001f));
            Assert.That(AnimationTimeMapper.MapLoopTime(10f * duration + 0.35f, start, end), Is.EqualTo(0.55f).Within(0.0001f));

            float negativeResult = AnimationTimeMapper.MapLoopTime(-0.3f, start, end);
            Assert.That(negativeResult, Is.GreaterThanOrEqualTo(start));
            Assert.That(negativeResult, Is.LessThan(end));

            float zeroResult = AnimationTimeMapper.MapLoopTime(-12.5f, 0f, 1.5f);
            Assert.That(zeroResult, Is.GreaterThanOrEqualTo(0f));
        }

        // Test 3
        [Test]
        public void MissingClipFallback_CrouchLightToAttackLight_CrouchBlockToBlock_AllMissingToAttackMedium()
        {
            AnimationBinding attackLight = CreateBinding(AnimationSlot.AttackLight, "AttackLightClip");
            AnimationBinding attackMedium = CreateBinding(AnimationSlot.AttackMedium, "AttackMediumClip");
            AnimationBinding block = CreateBinding(AnimationSlot.Block, "BlockClip");

            FighterAnimationSet partialSet = ScriptableObject.CreateInstance<FighterAnimationSet>();
            partialSet.Bindings = new[] { attackLight, attackMedium, block };
            _createdObjects.Add(partialSet);

            // Thiếu CrouchLight -> ra clip của AttackLight.
            AnimationBinding crouchLightResolved = partialSet.Resolve(AnimationSlot.CrouchLight);
            Assert.That(crouchLightResolved, Is.Not.Null);
            Assert.That(crouchLightResolved.Clip, Is.SameAs(attackLight.Clip));

            // Thiếu CrouchBlock -> ra clip của Block.
            AnimationBinding crouchBlockResolved = partialSet.Resolve(AnimationSlot.CrouchBlock);
            Assert.That(crouchBlockResolved, Is.Not.Null);
            Assert.That(crouchBlockResolved.Clip, Is.SameAs(block.Clip));

            // Thiếu hết trừ AttackMedium -> mọi slot đều ra AttackMedium.
            FighterAnimationSet minimalSet = ScriptableObject.CreateInstance<FighterAnimationSet>();
            minimalSet.Bindings = new[] { attackMedium };
            _createdObjects.Add(minimalSet);

            Array allSlots = Enum.GetValues(typeof(AnimationSlot));
            for (int i = 0; i < allSlots.Length; i++)
            {
                AnimationSlot slot = (AnimationSlot)allSlots.GetValue(i);
                AnimationBinding resolved = minimalSet.Resolve(slot);
                Assert.That(resolved, Is.Not.Null, $"Slot {slot} should fall back");
                Assert.That(resolved.Clip, Is.SameAs(attackMedium.Clip), $"Slot {slot} should fall back to AttackMedium");
            }
        }

        // Test 4
        [Test]
        public void StateToClipTable_EveryActionAndEveryMoveResolvesNonNullClip()
        {
            // Kiểm tra trên bộ đủ tất cả slot.
            Array allSlots = Enum.GetValues(typeof(AnimationSlot));
            AnimationBinding[] fullBindings = new AnimationBinding[allSlots.Length];
            for (int i = 0; i < allSlots.Length; i++)
            {
                AnimationSlot slot = (AnimationSlot)allSlots.GetValue(i);
                fullBindings[i] = CreateBinding(slot, slot.ToString());
            }

            FighterAnimationSet fullSet = ScriptableObject.CreateInstance<FighterAnimationSet>();
            fullSet.Bindings = fullBindings;
            _createdObjects.Add(fullSet);

            // Mọi FighterAction trong Combat đều ánh xạ qua AnimationStateResolver.ResolveSlot ra clip không rỗng.
            Array allActions = Enum.GetValues(typeof(FighterAction));
            for (int i = 0; i < allActions.Length; i++)
            {
                FighterAction action = (FighterAction)allActions.GetValue(i);
                FighterState state = new FighterState(0, 0, true)
                {
                    Action = action,
                    ActionTick = 1
                };
                AnimationSlot slot = AnimationStateResolver.ResolveSlot(state);
                AnimationBinding resolved = fullSet.Resolve(slot);
                Assert.That(resolved?.Clip, Is.Not.Null, $"Action {action} -> {slot} must resolve a clip");
            }

            // Kiểm tra thêm biến thể đi tới/lùi, đỡ ngồi, đứng dậy, thắng hiệp.
            FighterState walkFwd = new FighterState(0, 0, true) { Action = FighterAction.Standing, VelX = 50 };
            Assert.That(AnimationStateResolver.ResolveSlot(walkFwd), Is.EqualTo(AnimationSlot.WalkForward));
            FighterState walkBack = new FighterState(0, 0, true) { Action = FighterAction.Standing, VelX = -40 };
            Assert.That(AnimationStateResolver.ResolveSlot(walkBack), Is.EqualTo(AnimationSlot.WalkBack));
            FighterState crouchBlk = new FighterState(0, 0, true) { Action = FighterAction.Blockstun, IsCrouchBlocking = true };
            Assert.That(AnimationStateResolver.ResolveSlot(crouchBlk), Is.EqualTo(AnimationSlot.CrouchBlock));
            FighterState getUp = new FighterState(0, 0, true) { Action = FighterAction.KnockedDown, ActionTick = CombatConfig.KnockdownTicks - 10 };
            Assert.That(AnimationStateResolver.ResolveSlot(getUp), Is.EqualTo(AnimationSlot.GetUp));
            FighterState victory = new FighterState(0, 0, true) { Action = FighterAction.Standing };
            Assert.That(AnimationStateResolver.ResolveSlot(victory, isRoundWinner: true), Is.EqualTo(AnimationSlot.Victory));

            // Mọi đòn trong 13 đòn đều ánh xạ ra slot & clip không rỗng.
            (MoveKind kind, AttackStance stance, AttackStrength strength)[] all13 =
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

            for (int i = 0; i < all13.Length; i++)
            {
                AnimationSlot slot = AnimationStateResolver.ResolveAttackSlot(all13[i].kind, all13[i].stance, all13[i].strength);
                Assert.That(fullSet.Resolve(slot)?.Clip, Is.Not.Null, $"Move #{i} -> {slot}");
            }

            // Đồng thời kiểm tra trên asset thật YBotAnimationSet.asset (nếu đã dựng).
            FighterAnimationSet projectSet = AssetDatabase.LoadAssetAtPath<FighterAnimationSet>("Assets/_Game/Data/Animation/YBotAnimationSet.asset");
            Assert.That(projectSet, Is.Not.Null, "YBotAnimationSet.asset must exist");
            for (int i = 0; i < allSlots.Length; i++)
            {
                AnimationSlot slot = (AnimationSlot)allSlots.GetValue(i);
                Assert.That(projectSet.Resolve(slot)?.Clip, Is.Not.Null, $"Project YBotAnimationSet missing resolved clip for {slot}");
            }
        }
    }
}
