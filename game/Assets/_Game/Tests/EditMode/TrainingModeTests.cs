using System;
using System.Collections.Generic;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class TrainingModeTests
    {

        private static Match CreateTrainingMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? TestMatchHelpers.CreateNineMoveSet();
            return new Match(m, m, MatchRules.Training);
        }

        private static Match CreateVersusMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? TestMatchHelpers.CreateNineMoveSet();
            return new Match(m, m, MatchRules.Versus);
        }

        private static void StepWithDummy(Match match, DummyController dummy, FrameInput p1Input)
        {
            FrameInput p2Input = dummy.ComputeInput(match.State, match.Rules);
            match.Tick(p1Input, p2Input);
        }

        private static void SetupAirAttackAboutToActivate(
            Match match,
            MoveData airMove,
            AttackStrength strength,
            int p1X,
            int p1Y,
            int p2X)
        {
            FighterState p1 = new FighterState(p1X, p1Y, true);
            p1.Action = FighterAction.Attacking;
            p1.ActionTick = airMove.ActiveStartTick - 1;
            p1.CurrentMove = airMove;
            p1.CurrentMoveStrength = strength;
            p1.CurrentAttackStance = AttackStance.Airborne;
            p1.HasUsedAirAttack = true;
            p1.VelX = 0;
            p1.VelY = 0;
            match.State.P1 = p1;
            match.State.P2 = new FighterState(p2X, 0, false);
        }

        private static List<bool> RunRandomBlockSequence(uint seed, out int blockedCount)
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);
            DummyController dummy = new DummyController(DummyMode.RandomBlock, DummyTech.Off, seed);
            List<bool> results = new List<bool>(100);
            blockedCount = 0;

            for (int attempt = 0; attempt < 100; attempt++)
            {
                match.State.P1 = new FighterState(0, 0, true);
                match.State.P2 = new FighterState(600, 0, false);

                bool blocked = false;
                bool hit = false;

                StepWithDummy(match, dummy, new FrameInput(InputButtons.Light));
                for (int i = 0; i < 6; i++)
                {
                    StepWithDummy(match, dummy, default);
                    if (TestMatchHelpers.HasEvent(match, CombatEventType.Blocked)) blocked = true;
                    if (TestMatchHelpers.HasEvent(match, CombatEventType.Hit)) hit = true;
                }

                Assert.That(blocked ^ hit, Is.True, $"Attempt {attempt + 1} must either block or hit");
                results.Add(blocked);
                if (blocked) blockedCount++;

                // Chờ cả hai về Standing cho đòn kế tiếp cách quãng rõ ràng.
                for (int i = 0; i < 40 && !(match.State.HitstopTicks == 0 && match.State.P1.Action == FighterAction.Standing && match.State.P2.Action == FighterAction.Standing); i++)
                {
                    StepWithDummy(match, dummy, default);
                }
            }

            return results;
        }

        private static FrameAdvantageRecord MeasureWithTracker(
            MoveSet moves,
            FrameInput p1Tick1,
            FrameInput p1Hold,
            FrameInput p2Tick1,
            FrameInput p2Hold)
        {
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);
            FrameAdvantageTracker tracker = new FrameAdvantageTracker();

            for (int tick = 1; tick <= 120; tick++)
            {
                FrameInput p1 = tick == 1 ? p1Tick1 : p1Hold;
                FrameInput p2 = tick == 1 ? p2Tick1 : p2Hold;
                match.Tick(p1, p2);
                tracker.Observe(match.State, match.Events);
                if (tracker.Latest.HasValue)
                {
                    return tracker.Latest;
                }
            }

            return tracker.Latest;
        }

        private static FrameInput NextRandomP1Input(Random rng)
        {
            InputButtons buttons = InputButtons.None;

            int horiz = rng.Next(4);
            if (horiz == 1) buttons |= InputButtons.Left;
            else if (horiz == 2) buttons |= InputButtons.Right;

            int vert = rng.Next(6);
            if (vert == 1) buttons |= InputButtons.Up;
            else if (vert == 2 || vert == 3) buttons |= InputButtons.Down;

            int atk = rng.Next(7);
            if (atk == 1) buttons |= InputButtons.Light;
            else if (atk == 2) buttons |= InputButtons.Medium;
            else if (atk == 3) buttons |= InputButtons.Heavy;
            else if (atk == 4) buttons |= InputButtons.Light | InputButtons.Medium;

            return new FrameInput(buttons);
        }

        // Test 1
        [Test]
        public void DummyBasicModes_StandKeepsX_CrouchHurtbox1100_JumpRepeatsContinuously()
        {
            // Stand: 300 tick không bấm gì, X không đổi.
            Match standMatch = CreateTrainingMatch();
            DummyController standDummy = new DummyController(DummyMode.Stand);
            int initialX = standMatch.State.P2.X;
            for (int i = 0; i < 300; i++)
            {
                StepWithDummy(standMatch, standDummy, default);
                Assert.That(standMatch.State.P2.X, Is.EqualTo(initialX), $"Stand tick {i + 1}");
            }

            // Crouch: hurtbox cao 1100.
            Match crouchMatch = CreateTrainingMatch();
            DummyController crouchDummy = new DummyController(DummyMode.Crouch);
            StepWithDummy(crouchMatch, crouchDummy, default);
            Assert.That(crouchMatch.State.P2.Action, Is.EqualTo(FighterAction.Crouching));
            Box? crouchHurtbox = HitResolver.GetHurtbox(crouchMatch.State.P2);
            Assert.That(crouchHurtbox.HasValue, Is.True);
            Assert.That(crouchHurtbox.Value.Height, Is.EqualTo(CombatConfig.CrouchingHurtboxHeight));

            // Jump: nhảy liên tục như giữ phím Lên.
            Match jumpMatch = CreateTrainingMatch();
            DummyController jumpDummy = new DummyController(DummyMode.Jump);
            int jumpCount = 0;
            for (int i = 0; i < 120; i++)
            {
                StepWithDummy(jumpMatch, jumpDummy, default);
                if (TestMatchHelpers.HasEvent(jumpMatch, CombatEventType.JumpStarted))
                {
                    jumpCount++;
                }
            }

            Assert.That(jumpCount, Is.GreaterThanOrEqualTo(2));
        }

        // Test 2
        [Test]
        public void DummyFixedGuards_StandBlockBlocksLight_CrouchBlockBlocksCrouchLightAndGetsHitByAirMedium()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();

            // StandBlock đỡ được Nhẹ đứng.
            Match standBlockMatch = CreateTrainingMatch(moves);
            standBlockMatch.State.P1 = new FighterState(0, 0, true);
            standBlockMatch.State.P2 = new FighterState(600, 0, false);
            DummyController standBlockDummy = new DummyController(DummyMode.StandBlock);

            StepWithDummy(standBlockMatch, standBlockDummy, new FrameInput(InputButtons.Light));
            for (int i = 0; i < 3; i++) StepWithDummy(standBlockMatch, standBlockDummy, default);
            Assert.That(standBlockMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(standBlockMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));

            // CrouchBlock đỡ được Ngồi Nhẹ.
            Match crouchBlockLow = CreateTrainingMatch(moves);
            crouchBlockLow.State.P1 = new FighterState(0, 0, true);
            crouchBlockLow.State.P2 = new FighterState(600, 0, false);
            DummyController crouchBlockDummy = new DummyController(DummyMode.CrouchBlock);

            StepWithDummy(crouchBlockLow, crouchBlockDummy, new FrameInput(InputButtons.Down | InputButtons.Light));
            for (int i = 0; i < 3; i++) StepWithDummy(crouchBlockLow, crouchBlockDummy, new FrameInput(InputButtons.Down));
            Assert.That(crouchBlockLow.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(crouchBlockLow.State.P2.IsCrouchBlocking, Is.True);
            Assert.That(crouchBlockLow.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));

            // CrouchBlock bị trúng Không Vừa (đòn High).
            Match crouchBlockHigh = CreateTrainingMatch(moves);
            SetupAirAttackAboutToActivate(crouchBlockHigh, moves.AirMedium, AttackStrength.Medium, p1X: 0, p1Y: 600, p2X: 500);
            DummyController crouchBlockDummy2 = new DummyController(DummyMode.CrouchBlock);

            StepWithDummy(crouchBlockHigh, crouchBlockDummy2, default);
            Assert.That(crouchBlockHigh.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));
            Assert.That(crouchBlockHigh.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 550));
        }

        // Test 3
        [Test]
        public void BlockAll_BlocksLowHighAndMidCorrectly_DoesNotWalkWhenP1IdleFor120Ticks()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();

            // 1. Đỡ Ngồi Nhẹ (đỡ ngồi).
            Match lowMatch = CreateTrainingMatch(moves);
            lowMatch.State.P1 = new FighterState(0, 0, true);
            lowMatch.State.P2 = new FighterState(600, 0, false);
            DummyController lowDummy = new DummyController(DummyMode.BlockAll);

            StepWithDummy(lowMatch, lowDummy, new FrameInput(InputButtons.Down | InputButtons.Light));
            for (int i = 0; i < 3; i++) StepWithDummy(lowMatch, lowDummy, new FrameInput(InputButtons.Down));
            Assert.That(lowMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(lowMatch.State.P2.IsCrouchBlocking, Is.True);
            Assert.That(lowMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));

            // 2. Đỡ Không Vừa (đỡ đứng).
            Match highMatch = CreateTrainingMatch(moves);
            SetupAirAttackAboutToActivate(highMatch, moves.AirMedium, AttackStrength.Medium, p1X: 0, p1Y: 600, p2X: 500);
            DummyController highDummy = new DummyController(DummyMode.BlockAll);

            StepWithDummy(highMatch, highDummy, default);
            Assert.That(highMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(highMatch.State.P2.IsCrouchBlocking, Is.False);
            Assert.That(highMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));

            // 3. Đỡ Vừa đứng (đỡ đứng).
            Match midMatch = CreateTrainingMatch(moves);
            midMatch.State.P1 = new FighterState(0, 0, true);
            midMatch.State.P2 = new FighterState(600, 0, false);
            DummyController midDummy = new DummyController(DummyMode.BlockAll);

            StepWithDummy(midMatch, midDummy, new FrameInput(InputButtons.Medium));
            for (int i = 0; i < 6; i++) StepWithDummy(midMatch, midDummy, default);
            Assert.That(midMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(midMatch.State.P2.IsCrouchBlocking, Is.False);
            Assert.That(midMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));

            // 4. Khi người 1 không ra đòn trong 120 tick, X hình nộm không đổi.
            Match idleMatch = CreateTrainingMatch(moves);
            DummyController idleDummy = new DummyController(DummyMode.BlockAll);
            int startX = idleMatch.State.P2.X;
            for (int i = 0; i < 120; i++)
            {
                StepWithDummy(idleMatch, idleDummy, default);
                Assert.That(idleMatch.State.P2.X, Is.EqualTo(startX), $"Idle tick {i + 1}");
            }
        }

        // Test 4
        [Test]
        public void BlockAll_BlocksCrossUpAirMedium()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);

            // Dựng như Test 10 của TASK-008: P2 ở X=0 quay trái, P1 ở X=+300, Y=900 quay phải, tick sau Không Vừa active.
            SetupAirAttackAboutToActivate(match, moves.AirMedium, AttackStrength.Medium, p1X: 300, p1Y: 900, p2X: 0);
            DummyController dummy = new DummyController(DummyMode.BlockAll);

            StepWithDummy(match, dummy, default);
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.Blocked), Is.True);
        }

        // Test 5
        [Test]
        public void BlockAll_TrueComboLightMediumHeavyHitsAll3_GapAfterLightBlocksMedium()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();

            // Vế 1: Nhẹ trúng (vào Hitstun) rồi bật BlockAll -> combo Nhẹ -> Vừa -> Mạnh (cách 600) trúng cả 3 đòn.
            Match comboMatch = CreateTrainingMatch(moves);
            comboMatch.State.P1 = new FighterState(0, 0, true);
            comboMatch.State.P2 = new FighterState(600, 0, false);
            DummyController comboDummy = new DummyController(DummyMode.Stand);

            StepWithDummy(comboMatch, comboDummy, new FrameInput(InputButtons.Light));
            for (int i = 0; i < 3; i++) StepWithDummy(comboMatch, comboDummy, default);
            Assert.That(comboMatch.State.P2.ComboCount, Is.EqualTo(1));

            // Bật BlockAll ngay sau khi dính đòn 1: đang Hitstun không thể đỡ được combo thật.
            comboDummy.SetMode(DummyMode.BlockAll);

            for (int h = 1; h <= 7; h++)
            {
                StepWithDummy(comboMatch, comboDummy, h == 3 ? new FrameInput(InputButtons.Medium) : default);
            }
            for (int i = 1; i <= 7; i++) StepWithDummy(comboMatch, comboDummy, default);
            Assert.That(comboMatch.State.P2.ComboCount, Is.EqualTo(2));

            for (int h = 1; h <= 9; h++)
            {
                StepWithDummy(comboMatch, comboDummy, h == 3 ? new FrameInput(InputButtons.Heavy) : default);
            }
            for (int i = 1; i <= 11; i++) StepWithDummy(comboMatch, comboDummy, default);
            Assert.That(comboMatch.State.P2.ComboCount, Is.EqualTo(3));
            Assert.That(comboMatch.State.P2.ComboDamage, Is.EqualTo(1620));

            // Vế 2: Nhẹ trúng, bật BlockAll, đợi người 1 tự do rồi mới bấm Vừa -> Vừa bị đỡ.
            Match gapMatch = CreateTrainingMatch(moves);
            gapMatch.State.P1 = new FighterState(0, 0, true);
            gapMatch.State.P2 = new FighterState(600, 0, false);
            DummyController gapDummy = new DummyController(DummyMode.Stand);

            StepWithDummy(gapMatch, gapDummy, new FrameInput(InputButtons.Light));
            for (int i = 0; i < 3; i++) StepWithDummy(gapMatch, gapDummy, default);
            Assert.That(gapMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));

            gapDummy.SetMode(DummyMode.BlockAll);

            // Chờ hết hitstop và hết recovery của P1 (đến khi P1 tự do về Standing).
            for (int i = 0; i < 40 && !(gapMatch.State.HitstopTicks == 0 && gapMatch.State.P1.Action == FighterAction.Standing); i++)
            {
                StepWithDummy(gapMatch, gapDummy, default);
            }
            Assert.That(gapMatch.State.P1.Action, Is.EqualTo(FighterAction.Standing));

            // Bấm Vừa -> do có khoảng hở (Light +4 nhưng Medium startup 7), P2 hồi kịp và đỡ được.
            bool mediumBlocked = false;
            StepWithDummy(gapMatch, gapDummy, new FrameInput(InputButtons.Medium));
            for (int i = 0; i < 10; i++)
            {
                StepWithDummy(gapMatch, gapDummy, default);
                if (TestMatchHelpers.HasEvent(gapMatch, CombatEventType.Blocked))
                {
                    mediumBlocked = true;
                    break;
                }
            }

            Assert.That(mediumBlocked, Is.True);
            Assert.That(gapMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
        }

    }
}
