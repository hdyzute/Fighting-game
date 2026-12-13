using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class CpuControllerTests
    {
        private const InputButtons AttackButtonsMask =
            InputButtons.Light | InputButtons.Medium | InputButtons.Heavy | InputButtons.Special | InputButtons.Super;

        private static Match CreateTrainingMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? TestMatchHelpers.CreateFull13MoveSet();
            return new Match(m, m, MatchRules.Training);
        }

        private static Match CreateVersusMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? TestMatchHelpers.CreateFull13MoveSet();
            return new Match(m, m, MatchRules.Versus);
        }

        private static int CountBlocksAgainstCrouchLight(CpuProfile profile, int attempts, uint baseSeed)
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            int blocked = 0;

            for (int i = 0; i < attempts; i++)
            {
                Match match = CreateTrainingMatch(moves);
                match.State.P1 = new FighterState(0, 0, true);
                match.State.P2 = new FighterState(800, 0, false);
                CpuController cpu = new CpuController(2, profile, seed: baseSeed + (uint)(i * 131));

                bool wasBlocked = false;
                for (int t = 1; t <= 8; t++)
                {
                    FrameInput p1In = t == 1 ? new FrameInput(InputButtons.Down | InputButtons.Light) : new FrameInput(InputButtons.Down);
                    FrameInput p2In = cpu.ComputeInput(match.State);
                    match.Tick(p1In, p2In);

                    if (TestMatchHelpers.HasEvent(match, CombatEventType.Blocked))
                    {
                        wasBlocked = true;
                        break;
                    }

                    if (TestMatchHelpers.HasEvent(match, CombatEventType.Hit))
                    {
                        break;
                    }
                }

                if (wasBlocked)
                {
                    blocked++;
                }
            }

            return blocked;
        }

        private static int CountAntiAirHits(CpuProfile profile, int trials, uint baseSeed)
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            int antiAirHits = 0;

            for (int i = 0; i < trials; i++)
            {
                Match match = CreateTrainingMatch(moves);
                match.State.P1 = new FighterState(0, 0, true);
                match.State.P2 = new FighterState(1800, 0, false);
                CpuController cpu = new CpuController(2, profile, seed: baseSeed + (uint)(i * 173));

                bool hitMidAir = false;
                for (int t = 1; t <= 48; t++)
                {
                    FrameInput p1In = t == 1 ? new FrameInput(InputButtons.Up | InputButtons.Right) : default;
                    FrameInput p2In = cpu.ComputeInput(match.State);
                    match.Tick(p1In, p2In);

                    if (match.State.P1.Action == FighterAction.AirHitstun)
                    {
                        hitMidAir = true;
                        break;
                    }
                }

                if (hitMidAir)
                {
                    antiAirHits++;
                }
            }

            return antiAirHits;
        }

        private static int RunComboAfterLightHit(
            MoveSet moves,
            CpuProfile profile,
            int meter,
            uint seed,
            out bool usedSuperAndZeroMeter)
        {
            usedSuperAndZeroMeter = false;
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            FighterState p2 = new FighterState(600, 0, false);
            p2.Meter = meter;
            match.State.P2 = p2;

            CpuController cpu = new CpuController(2, profile, seed);

            // Cho đòn Nhẹ của máy (P2) trúng P1 trước.
            match.Tick(default, new FrameInput(InputButtons.Light));
            for (int t = 2; t <= 4; t++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Hitstun));
            Assert.That(match.State.P1.ComboCount, Is.EqualTo(1));

            int maxCombo = 1;
            bool sawSuper = false;

            for (int t = 0; t < 160; t++)
            {
                FrameInput p2In = cpu.ComputeInput(match.State);
                match.Tick(default, p2In);

                if (TestMatchHelpers.HasEvent(match, CombatEventType.SuperActivated))
                {
                    sawSuper = true;
                }

                if (match.State.P1.ComboCount > maxCombo)
                {
                    maxCombo = match.State.P1.ComboCount;
                }

                if (match.State.HitstopTicks == 0 &&
                    match.State.SuperFreezeTicks == 0 &&
                    match.State.P1.Action == FighterAction.Standing)
                {
                    break;
                }
            }

            usedSuperAndZeroMeter = sawSuper && match.State.P2.Meter == 0;
            return maxCombo;
        }

        private static int CountThrowTechs(CpuProfile profile, int throws, uint baseSeed)
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            int teched = 0;

            for (int i = 0; i < throws; i++)
            {
                Match match = CreateTrainingMatch(moves);
                match.State.P1 = new FighterState(0, 0, true);
                match.State.P2 = new FighterState(650, 0, false);
                CpuController cpu = new CpuController(2, profile, seed: baseSeed + (uint)(i * 197));

                // Cho P1 bắt đầu ném (đứng gần) và máy quan sát từ tick 1.
                for (int t = 1; t <= 20; t++)
                {
                    FrameInput p1In = t == 1 ? new FrameInput(InputButtons.Light | InputButtons.Medium) : default;
                    FrameInput p2In = cpu.ComputeInput(match.State);
                    // Trong 5 tick đầu không để máy đánh ngắt ném để đo riêng xác suất gỡ ném.
                    if (t <= 5)
                    {
                        p2In = default;
                    }

                    match.Tick(p1In, p2In);
                    if (TestMatchHelpers.HasEvent(match, CombatEventType.ThrowTech))
                    {
                        teched++;
                        break;
                    }
                }
            }

            return teched;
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

            int atk = rng.Next(10);
            if (atk == 1) buttons |= InputButtons.Light;
            else if (atk == 2) buttons |= InputButtons.Medium;
            else if (atk == 3) buttons |= InputButtons.Heavy;
            else if (atk == 4) buttons |= InputButtons.Special;
            else if (atk == 5) buttons |= InputButtons.Super;
            else if (atk == 6) buttons |= InputButtons.Light | InputButtons.Medium;

            return new FrameInput(buttons);
        }

        // Test 1
        [Test]
        public void Deterministic3000Ticks_NormalCpuVsRandomP1_IdenticalRunsAndMidMatchClone()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[3000];
            for (int i = 0; i < 3000; i++)
            {
                p1Inputs[i] = NextRandomP1Input(rng);
            }

            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            Match matchA = CreateVersusMatch(moves);
            Match matchB = CreateVersusMatch(moves);
            CpuController cpuA = new CpuController(2, CpuProfile.Normal, seed: 98765u);
            CpuController cpuB = new CpuController(2, CpuProfile.Normal, seed: 98765u);
            CpuController clonedCpu = null;
            Match clonedMatch = null;

            for (int tick = 0; tick < 3000; tick++)
            {
                if (tick == 1500)
                {
                    clonedCpu = cpuA.Clone();
                    clonedMatch = CreateVersusMatch(moves);
                    // Chạy song song từ cùng trạng thái snapshot ở tick 1500.
                    TestMatchHelpers.CopyMatchState(matchA.State, clonedMatch.State);
                }

                FrameInput p2A = cpuA.ComputeInput(matchA.State);
                FrameInput p2B = cpuB.ComputeInput(matchB.State);
                Assert.That(p2A.Buttons, Is.EqualTo(p2B.Buttons), $"Tick {tick + 1} cpu input");

                if (clonedCpu != null)
                {
                    FrameInput p2Clone = clonedCpu.ComputeInput(clonedMatch.State);
                    Assert.That(p2Clone.Buttons, Is.EqualTo(p2A.Buttons), $"Cloned tick {tick + 1} input");
                    clonedMatch.Tick(p1Inputs[tick], p2Clone);
                }

                matchA.Tick(p1Inputs[tick], p2A);
                matchB.Tick(p1Inputs[tick], p2B);

                Assert.That(matchA.Events.Count, Is.EqualTo(matchB.Events.Count), $"Tick {tick + 1} event count");
                for (int e = 0; e < matchA.Events.Count; e++)
                {
                    Assert.That(matchA.Events[e], Is.EqualTo(matchB.Events[e]), $"Tick {tick + 1} event {e}");
                }
            }

            TestMatchHelpers.AssertMatchStatesEqual(matchA.State, matchB.State);
            Assert.That(cpuA.RngState, Is.EqualTo(cpuB.RngState));
        }

        // Test 2
        [Test]
        public void NoInputReadingAndNoStateMutation_ReplayWithRecordedCpuInputsMatchesEveryTick()
        {
            Random rng = new Random(2026);
            FrameInput[] p1Inputs = new FrameInput[600];
            FrameInput[] recordedP2 = new FrameInput[600];
            for (int i = 0; i < 600; i++)
            {
                p1Inputs[i] = NextRandomP1Input(rng);
            }

            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            Match withCpu = CreateTrainingMatch(moves);
            CpuController cpu = new CpuController(2, CpuProfile.Hard, seed: 4242u);

            for (int tick = 0; tick < 600; tick++)
            {
                MatchState beforeCall = withCpu.State.Clone();
                FrameInput p2 = cpu.ComputeInput(withCpu.State);
                // ComputeInput không được làm thay đổi MatchState.
                TestMatchHelpers.AssertMatchStatesEqual(withCpu.State, beforeCall);

                recordedP2[tick] = p2;
                withCpu.Tick(p1Inputs[tick], p2);
            }

            Match replay = CreateTrainingMatch(moves);
            for (int tick = 0; tick < 600; tick++)
            {
                replay.Tick(p1Inputs[tick], recordedP2[tick]);
            }

            TestMatchHelpers.AssertMatchStatesEqual(withCpu.State, replay.State);
        }

        // Test 3
        [Test]
        public void ReactionTime_HardCpuDoesNotChangeInputBeforeTick9AfterP1StartsHeavy()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();

            Match idleMatch = CreateTrainingMatch(moves);
            idleMatch.State.P1 = new FighterState(0, 0, true);
            idleMatch.State.P2 = new FighterState(1050, 0, false);

            Match heavyMatch = CreateTrainingMatch(moves);
            heavyMatch.State.P1 = new FighterState(0, 0, true);
            heavyMatch.State.P2 = new FighterState(1050, 0, false);

            CpuController cpuIdle = new CpuController(2, CpuProfile.Hard, seed: 111u);
            CpuController cpuHeavy = cpuIdle.Clone();

            // Tick 1..9 (trước khi đủ 9 tick phản ứng kể từ lúc P1 ra Mạnh):
            // đầu ra của máy Khó ở hai trận phải giống nhau hoàn toàn từng tick.
            for (int tick = 1; tick <= 9; tick++)
            {
                FrameInput p2Idle = cpuIdle.ComputeInput(idleMatch.State);
                FrameInput p2Heavy = cpuHeavy.ComputeInput(heavyMatch.State);

                Assert.That(p2Heavy.Buttons, Is.EqualTo(p2Idle.Buttons), $"Must not react before tick 9 (tick {tick})");

                FrameInput p1HeavyInput = tick == 1 ? new FrameInput(InputButtons.Heavy) : default;
                idleMatch.Tick(default, p2Idle);
                heavyMatch.Tick(p1HeavyInput, p2Heavy);
            }
        }

        // Test 4
        [Test]
        public void Blocking_100SpacedCrouchLights_HardBlocksAtLeast65_EasyBlocksAtMost45()
        {
            int hardBlocks = CountBlocksAgainstCrouchLight(CpuProfile.Hard, attempts: 100, baseSeed: 3001u);
            int easyBlocks = CountBlocksAgainstCrouchLight(CpuProfile.Easy, attempts: 100, baseSeed: 4001u);
            TestContext.WriteLine($"[TASK-013 Test 4 CrouchLight] Hard={hardBlocks}/100, Easy={easyBlocks}/100");

            Assert.That(hardBlocks, Is.GreaterThanOrEqualTo(65), $"Hard blocked {hardBlocks}/100");
            Assert.That(easyBlocks, Is.LessThanOrEqualTo(45), $"Easy blocked {easyBlocks}/100");
        }

        // Test 5
        [Test]
        public void AntiAir_50ForwardJumpsFrom1800_HardHitsAirAtLeast25_EasyAtMost15()
        {
            int hardAntiAirs = CountAntiAirHits(CpuProfile.Hard, trials: 50, baseSeed: 5001u);
            int easyAntiAirs = CountAntiAirHits(CpuProfile.Easy, trials: 50, baseSeed: 6001u);

            Assert.That(hardAntiAirs, Is.GreaterThanOrEqualTo(25), $"Hard anti-aired {hardAntiAirs}/50");
            Assert.That(easyAntiAirs, Is.LessThanOrEqualTo(15), $"Easy anti-aired {easyAntiAirs}/50");
        }

    }
}
