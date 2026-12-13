using System;
using System.Collections.Generic;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class TrainingModeTests
    {

        // Test 6
        [Test]
        public void BlockAfterFirstHit_FirstLightHits_FollowUpMediumBlocked_After60FreeTicksNextLightHits()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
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
                if (TestMatchHelpers.HasEvent(match, CombatEventType.Blocked))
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
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();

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
                if (TestMatchHelpers.HasEvent(techMatch, CombatEventType.ThrowTech))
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
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();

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
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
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
                if (TestMatchHelpers.HasEvent(match, CombatEventType.Landed))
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
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();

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

            TestMatchHelpers.AssertMatchStatesEqual(withTracker.State, withoutTracker.State);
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

            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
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

            TestMatchHelpers.AssertMatchStatesEqual(matchA.State, matchB.State);
            Assert.That(dummyA.RngState, Is.EqualTo(dummyB.RngState));
        }

    }
}
