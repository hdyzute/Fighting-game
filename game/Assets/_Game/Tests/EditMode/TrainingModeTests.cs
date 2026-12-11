using System;
using System.Collections.Generic;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class TrainingModeTests
    {
        private static MoveSet CreateFullMoveSet()
        {
            MoveData light = new MoveData(
                startup: 4, active: 3, recovery: 7,
                damage: 300, hitstun: 13, hitstop: 7, pushback: 250,
                hitbox: new Box(350, 1000, 500, 300),
                hitLevel: HitLevel.Mid, blockstun: 10, blockHitstop: 5, blockPushback: 500);

            MoveData medium = new MoveData(
                startup: 7, active: 3, recovery: 14,
                damage: 600, hitstun: 21, hitstop: 9, pushback: 350,
                hitbox: new Box(450, 800, 600, 400),
                hitLevel: HitLevel.Mid, blockstun: 14, blockHitstop: 7, blockPushback: 700);

            MoveData heavy = new MoveData(
                startup: 11, active: 4, recovery: 20,
                damage: 900, hitstun: 25, hitstop: 11, pushback: 900,
                hitbox: new Box(550, 900, 700, 400),
                hitLevel: HitLevel.Mid, blockstun: 17, blockHitstop: 9, blockPushback: 1000);

            MoveData crouchLight = new MoveData(
                startup: 4, active: 2, recovery: 8,
                damage: 250, hitstun: 13, hitstop: 7, pushback: 250,
                hitbox: new Box(400, 100, 500, 300),
                hitLevel: HitLevel.Low, blockstun: 10, blockHitstop: 5, blockPushback: 450);

            MoveData crouchMedium = new MoveData(
                startup: 7, active: 3, recovery: 15,
                damage: 550, hitstun: 20, hitstop: 9, pushback: 350,
                hitbox: new Box(500, 50, 700, 250),
                hitLevel: HitLevel.Low, blockstun: 14, blockHitstop: 7, blockPushback: 650);

            MoveData crouchHeavy = new MoveData(
                startup: 10, active: 3, recovery: 24,
                damage: 900, hitstun: 0, hitstop: 11, pushback: 600,
                hitbox: new Box(550, 0, 800, 250),
                hitLevel: HitLevel.Low, blockstun: 18, blockHitstop: 9, blockPushback: 1000,
                knockdown: true);

            MoveData airLight = new MoveData(
                startup: 4, active: 6, recovery: 8,
                damage: 300, hitstun: 14, hitstop: 7, pushback: 300,
                hitbox: new Box(300, -100, 500, 400),
                hitLevel: HitLevel.High, blockstun: 12, blockHitstop: 5, blockPushback: 400);

            MoveData airMedium = new MoveData(
                startup: 6, active: 5, recovery: 12,
                damage: 550, hitstun: 18, hitstop: 9, pushback: 350,
                hitbox: new Box(150, -300, 700, 450),
                hitLevel: HitLevel.High, blockstun: 15, blockHitstop: 7, blockPushback: 500);

            MoveData airHeavy = new MoveData(
                startup: 9, active: 5, recovery: 14,
                damage: 850, hitstun: 21, hitstop: 11, pushback: 400,
                hitbox: new Box(450, -350, 700, 500),
                hitLevel: HitLevel.High, blockstun: 18, blockHitstop: 9, blockPushback: 600);

            return new MoveSet(
                light, medium, heavy,
                crouchLight, crouchMedium, crouchHeavy,
                airLight, airMedium, airHeavy);
        }

        private static Match CreateTrainingMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? CreateFullMoveSet();
            return new Match(m, m, MatchRules.Training);
        }

        private static Match CreateVersusMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? CreateFullMoveSet();
            return new Match(m, m, MatchRules.Versus);
        }

        private static void StepWithDummy(Match match, DummyController dummy, FrameInput p1Input)
        {
            FrameInput p2Input = dummy.ComputeInput(match.State, match.Rules);
            match.Tick(p1Input, p2Input);
        }

        private static bool HasEvent(Match match, CombatEventType type)
        {
            for (int i = 0; i < match.Events.Count; i++)
            {
                if (match.Events[i].Type == type)
                {
                    return true;
                }
            }

            return false;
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
                if (HasEvent(jumpMatch, CombatEventType.JumpStarted))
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
            MoveSet moves = CreateFullMoveSet();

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
            MoveSet moves = CreateFullMoveSet();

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
            MoveSet moves = CreateFullMoveSet();
            Match match = CreateTrainingMatch(moves);

            // Dựng như Test 10 của TASK-008: P2 ở X=0 quay trái, P1 ở X=+300, Y=900 quay phải, tick sau Không Vừa active.
            SetupAirAttackAboutToActivate(match, moves.AirMedium, AttackStrength.Medium, p1X: 300, p1Y: 900, p2X: 0);
            DummyController dummy = new DummyController(DummyMode.BlockAll);

            StepWithDummy(match, dummy, default);
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(HasEvent(match, CombatEventType.Blocked), Is.True);
        }

        // Test 5
        [Test]
        public void BlockAll_TrueComboLightMediumHeavyHitsAll3_GapAfterLightBlocksMedium()
        {
            MoveSet moves = CreateFullMoveSet();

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
                if (HasEvent(gapMatch, CombatEventType.Blocked))
                {
                    mediumBlocked = true;
                    break;
                }
            }

            Assert.That(mediumBlocked, Is.True);
            Assert.That(gapMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
        }

        // Test 6
        [Test]
        public void BlockAfterFirstHit_FirstLightHits_FollowUpMediumBlocked_After60FreeTicksNextLightHits()
        {
            MoveSet moves = CreateFullMoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);
            DummyController dummy = new DummyController(DummyMode.BlockAfterFirstHit);

            // Đòn Nhẹ đầu tiên trúng.
            StepWithDummy(match, dummy, new FrameInput(InputButtons.Light));
            for (int i = 0; i < 3; i++) StepWithDummy(match, dummy, default);
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 300));

            // Đợi cả hai tự do (Standing).
            for (int i = 0; i < 40 && !(match.State.HitstopTicks == 0 && match.State.P1.Action == FighterAction.Standing && match.State.P2.Action == FighterAction.Standing); i++)
            {
                StepWithDummy(match, dummy, default);
            }
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Standing));

            // Đưa P1 áp sát lại và đánh Vừa -> bị đỡ!
            match.State.P1 = new FighterState(match.State.P2.X - 600, 0, true);
            bool mediumBlocked = false;
            StepWithDummy(match, dummy, new FrameInput(InputButtons.Medium));
            for (int i = 0; i < 10; i++)
            {
                StepWithDummy(match, dummy, default);
                if (HasEvent(match, CombatEventType.Blocked))
                {
                    mediumBlocked = true;
                    break;
                }
            }
            Assert.That(mediumBlocked, Is.True);

            // Đợi cả hai tự do lại rồi đứng yên 60 tick không chạm.
            for (int i = 0; i < 50 && !(match.State.HitstopTicks == 0 && match.State.P1.Action == FighterAction.Standing && match.State.P2.Action == FighterAction.Standing); i++)
            {
                StepWithDummy(match, dummy, default);
            }
            for (int i = 0; i < 60; i++)
            {
                StepWithDummy(match, dummy, default);
            }

            // Đưa P1 áp sát lại và đánh Nhẹ -> lại trúng!
            match.State.P1 = new FighterState(match.State.P2.X - 600, 0, true);
            int hpBefore = match.State.P2.Health;
            StepWithDummy(match, dummy, new FrameInput(InputButtons.Light));
            for (int i = 0; i < 3; i++) StepWithDummy(match, dummy, default);
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));
            Assert.That(match.State.P2.Health, Is.EqualTo(hpBefore - 300));
        }

        // Test 7
        [Test]
        public void RandomBlock_100SpacedLights_BlocksBetween30And70_SameSeedProducesExactSameSequence()
        {
            List<bool> runA = RunRandomBlockSequence(seed: 777u, out int blockedCountA);
            List<bool> runB = RunRandomBlockSequence(seed: 777u, out int blockedCountB);

            Assert.That(runA.Count, Is.EqualTo(100));
            Assert.That(blockedCountA, Is.InRange(30, 70));
            Assert.That(blockedCountB, Is.EqualTo(blockedCountA));
            Assert.That(runB, Is.EqualTo(runA));
        }

        // Test 8
        [Test]
        public void DummyTech_OnTechsThrowWithThrowTechEvent_OffTakes1200Damage()
        {
            MoveSet moves = CreateFullMoveSet();

            // DummyTech = On -> bị ném là gỡ, có sự kiện ThrowTech, 0 sát thương.
            Match techMatch = CreateTrainingMatch(moves);
            techMatch.State.P1 = new FighterState(0, 0, true);
            techMatch.State.P2 = new FighterState(700, 0, false);
            DummyController techDummy = new DummyController(DummyMode.Stand, DummyTech.On);

            bool sawTech = false;
            StepWithDummy(techMatch, techDummy, new FrameInput(InputButtons.Light | InputButtons.Medium));
            for (int i = 0; i < 20; i++)
            {
                StepWithDummy(techMatch, techDummy, default);
                if (HasEvent(techMatch, CombatEventType.ThrowTech))
                {
                    sawTech = true;
                    break;
                }
            }

            Assert.That(sawTech, Is.True);
            Assert.That(techMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));

            // DummyTech = Off -> bị ném mất 1200.
            Match noTechMatch = CreateTrainingMatch(moves);
            noTechMatch.State.P1 = new FighterState(0, 0, true);
            noTechMatch.State.P2 = new FighterState(700, 0, false);
            DummyController noTechDummy = new DummyController(DummyMode.Stand, DummyTech.Off);

            StepWithDummy(noTechMatch, noTechDummy, new FrameInput(InputButtons.Light | InputButtons.Medium));
            for (int i = 0; i < 4 + 30; i++)
            {
                StepWithDummy(noTechMatch, noTechDummy, default);
            }

            Assert.That(noTechMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 1200));
        }

        // Test 9
        [Test]
        public void HealthRegen_TrainingHealsAtTick60NotTick59_VersusDoesNotHeal()
        {
            MoveSet moves = CreateFullMoveSet();

            // Training: Nhẹ trúng, 59 tick sau khi cả hai tự do chưa hồi, tick 60 về 10000.
            Match trainMatch = CreateTrainingMatch(moves);
            trainMatch.State.P1 = new FighterState(0, 0, true);
            trainMatch.State.P2 = new FighterState(600, 0, false);

            trainMatch.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) trainMatch.Tick(default, default);
            Assert.That(trainMatch.State.P2.Health, Is.EqualTo(9700));

            for (int i = 0; i < 40 && !(trainMatch.State.HitstopTicks == 0 && trainMatch.State.P1.Action == FighterAction.Standing && trainMatch.State.P2.Action == FighterAction.Standing); i++)
            {
                trainMatch.Tick(default, default);
            }
            Assert.That(trainMatch.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(trainMatch.State.P2.Action, Is.EqualTo(FighterAction.Standing));

            for (int t = 1; t <= 59; t++)
            {
                trainMatch.Tick(default, default);
                Assert.That(trainMatch.State.P2.Health, Is.EqualTo(9700), $"Free tick {t}");
            }

            trainMatch.Tick(default, default);
            Assert.That(trainMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));

            // Versus: không hồi.
            Match versusMatch = CreateVersusMatch(moves);
            for (int i = 0; i < versusMatch.Rules.IntroTicks; i++) versusMatch.Tick(default, default);
            versusMatch.State.P1 = new FighterState(0, 0, true);
            versusMatch.State.P2 = new FighterState(600, 0, false);

            versusMatch.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) versusMatch.Tick(default, default);
            Assert.That(versusMatch.State.P2.Health, Is.EqualTo(9700));

            for (int i = 0; i < 120; i++) versusMatch.Tick(default, default);
            Assert.That(versusMatch.State.P2.Health, Is.EqualTo(9700));
        }

        // Test 10
        [Test]
        public void TrainingKO_RestartsAfter60TicksOnGroundWithFullHealthAndInitialPositions()
        {
            MoveSet moves = CreateFullMoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            FighterState p2 = new FighterState(600, 0, false);
            p2.Health = 300;
            match.State.P2 = p2;

            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(default, default);
            Assert.That(match.State.IsRoundOver, Is.True);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.RoundEnd));

            // Chờ người thua chạm đất.
            bool landed = false;
            for (int i = 0; i < 120; i++)
            {
                match.Tick(default, default);
                if (HasEvent(match, CombatEventType.Landed))
                {
                    landed = true;
                    break;
                }
            }
            Assert.That(landed, Is.True);
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));

            // 59 tick sau khi chạm đất: vẫn đang RoundEnd.
            for (int i = 1; i <= 59; i++)
            {
                match.Tick(default, default);
                Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.RoundEnd), $"KO ground tick {i}");
            }

            // Đúng tick thứ 60: đấu lại từ đầu, đủ máu, vị trí ban đầu.
            match.Tick(default, default);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Fighting));
            Assert.That(match.State.IsRoundOver, Is.False);
            Assert.That(match.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P1.X, Is.EqualTo(MatchState.InitialPlayer1X));
            Assert.That(match.State.P2.X, Is.EqualTo(MatchState.InitialPlayer2X));
        }

        // Test 11
        [Test]
        public void FrameAdvantageTracker_ReportsExactStartupAndAdvantage_DoesNotModifyMatchState()
        {
            MoveSet moves = CreateFullMoveSet();

            // 1. Nhẹ đứng trúng -> Startup 4, +4, HIT.
            FrameAdvantageRecord lightHit = MeasureWithTracker(
                moves,
                new FrameInput(InputButtons.Light),
                default,
                default,
                default);
            Assert.That(lightHit.HasValue, Is.True);
            Assert.That(lightHit.Startup, Is.EqualTo(4));
            Assert.That(lightHit.Advantage, Is.EqualTo(4));
            Assert.That(lightHit.Kind, Is.EqualTo(ContactKind.Hit));

            // 2. Vừa đứng bị đỡ -> Startup 7, -2, BLOCK.
            FrameInput p2Guard = new FrameInput(InputButtons.Right | InputButtons.Down);
            FrameAdvantageRecord medBlock = MeasureWithTracker(
                moves,
                new FrameInput(InputButtons.Medium),
                default,
                p2Guard,
                p2Guard);
            Assert.That(medBlock.HasValue, Is.True);
            Assert.That(medBlock.Startup, Is.EqualTo(7));
            Assert.That(medBlock.Advantage, Is.EqualTo(-2));
            Assert.That(medBlock.Kind, Is.EqualTo(ContactKind.Block));

            // 3. Ngồi Mạnh bị đỡ -> -8, BLOCK.
            FrameAdvantageRecord sweepBlock = MeasureWithTracker(
                moves,
                new FrameInput(InputButtons.Down | InputButtons.Heavy),
                new FrameInput(InputButtons.Down),
                p2Guard,
                p2Guard);
            Assert.That(sweepBlock.HasValue, Is.True);
            Assert.That(sweepBlock.Startup, Is.EqualTo(10));
            Assert.That(sweepBlock.Advantage, Is.EqualTo(-8));
            Assert.That(sweepBlock.Kind, Is.EqualTo(ContactKind.Block));

            // 4. Ném trúng -> +20, THROW.
            FrameAdvantageRecord throwHit = MeasureWithTracker(
                moves,
                new FrameInput(InputButtons.Light | InputButtons.Medium),
                default,
                default,
                default);
            Assert.That(throwHit.HasValue, Is.True);
            Assert.That(throwHit.Advantage, Is.EqualTo(20));
            Assert.That(throwHit.Kind, Is.EqualTo(ContactKind.Throw));

            // 5. Tracker không làm đổi MatchState (so bản có tracker và bản không có tracker).
            Match withTracker = CreateTrainingMatch(moves);
            Match withoutTracker = CreateTrainingMatch(moves);
            withTracker.State.P1 = new FighterState(0, 0, true);
            withTracker.State.P2 = new FighterState(600, 0, false);
            withoutTracker.State.P1 = new FighterState(0, 0, true);
            withoutTracker.State.P2 = new FighterState(600, 0, false);
            FrameAdvantageTracker tracker = new FrameAdvantageTracker();

            for (int tick = 1; tick <= 60; tick++)
            {
                FrameInput p1 = tick == 1 ? new FrameInput(InputButtons.Light) : default;
                withTracker.Tick(p1, default);
                tracker.Observe(withTracker.State, withTracker.Events);
                withoutTracker.Tick(p1, default);
            }

            AssertMatchStatesEqual(withTracker.State, withoutTracker.State);
        }

        // Test 12
        [Test]
        public void Deterministic3000TicksTraining_RandomP1AndRandomBlockDummyWithTechOn_IdenticalStateAndEvents()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[3000];
            for (int i = 0; i < 3000; i++)
            {
                p1Inputs[i] = NextRandomP1Input(rng);
            }

            MoveSet moves = CreateFullMoveSet();
            Match matchA = CreateTrainingMatch(moves);
            Match matchB = CreateTrainingMatch(moves);
            DummyController dummyA = new DummyController(DummyMode.RandomBlock, DummyTech.On, seed: 54321u);
            DummyController dummyB = dummyA.Clone();

            for (int tick = 0; tick < 3000; tick++)
            {
                FrameInput p2A = dummyA.ComputeInput(matchA.State, matchA.Rules);
                FrameInput p2B = dummyB.ComputeInput(matchB.State, matchB.Rules);
                Assert.That(p2A.Buttons, Is.EqualTo(p2B.Buttons), $"Tick {tick + 1} dummy input");

                matchA.Tick(p1Inputs[tick], p2A);
                matchB.Tick(p1Inputs[tick], p2B);

                Assert.That(matchA.Events.Count, Is.EqualTo(matchB.Events.Count), $"Tick {tick + 1} event count");
                for (int e = 0; e < matchA.Events.Count; e++)
                {
                    Assert.That(matchA.Events[e], Is.EqualTo(matchB.Events[e]), $"Tick {tick + 1} event {e}");
                }
            }

            AssertMatchStatesEqual(matchA.State, matchB.State);
            Assert.That(dummyA.RngState, Is.EqualTo(dummyB.RngState));
        }

        private static List<bool> RunRandomBlockSequence(uint seed, out int blockedCount)
        {
            MoveSet moves = CreateFullMoveSet();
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
                    if (HasEvent(match, CombatEventType.Blocked)) blocked = true;
                    if (HasEvent(match, CombatEventType.Hit)) hit = true;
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

        private static void AssertMatchStatesEqual(MatchState a, MatchState b)
        {
            Assert.That(a.Tick, Is.EqualTo(b.Tick));
            Assert.That(a.Phase, Is.EqualTo(b.Phase));
            Assert.That(a.PhaseTick, Is.EqualTo(b.PhaseTick));
            Assert.That(a.HitstopTicks, Is.EqualTo(b.HitstopTicks));
            Assert.That(a.IsRoundOver, Is.EqualTo(b.IsRoundOver));
            Assert.That(a.RoundWinner, Is.EqualTo(b.RoundWinner));
            Assert.That(a.TrainingFreeTicks, Is.EqualTo(b.TrainingFreeTicks));
            AssertFightersEqual(a.P1, b.P1);
            AssertFightersEqual(a.P2, b.P2);
        }

        private static void AssertFightersEqual(FighterState a, FighterState b)
        {
            Assert.That(a.X, Is.EqualTo(b.X));
            Assert.That(a.Y, Is.EqualTo(b.Y));
            Assert.That(a.FacingRight, Is.EqualTo(b.FacingRight));
            Assert.That(a.Action, Is.EqualTo(b.Action));
            Assert.That(a.ActionTick, Is.EqualTo(b.ActionTick));
            Assert.That(a.VelX, Is.EqualTo(b.VelX));
            Assert.That(a.VelY, Is.EqualTo(b.VelY));
            Assert.That(a.Health, Is.EqualTo(b.Health));
            Assert.That(a.ComboCount, Is.EqualTo(b.ComboCount));
            Assert.That(a.ComboDamage, Is.EqualTo(b.ComboDamage));
            Assert.That(a.IsCrouchBlocking, Is.EqualTo(b.IsCrouchBlocking));
        }
    }
}
