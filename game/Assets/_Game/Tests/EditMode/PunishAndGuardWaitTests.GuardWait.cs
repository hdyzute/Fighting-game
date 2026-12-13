using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class PunishAndGuardWaitTests
    {

        // Test 5
        [Test]
        public void GuardWait_100SpacedCrouchLightsAt800_HardAtLeast50_NormalAtLeast25_EasyAtMost30()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet(300, 400, 300);
            int hardBlocks = CountGuardWaitBlocks(moves, CpuProfile.Hard, 100, 21001u);
            int normalBlocks = CountGuardWaitBlocks(moves, CpuProfile.Normal, 100, 22001u);
            int easyBlocks = CountGuardWaitBlocks(moves, CpuProfile.Easy, 100, 23001u);

            TestContext.WriteLine($"[TASK-014 Test 5] GuardWait CrouchLight blocks: Hard={hardBlocks}/100, Normal={normalBlocks}/100, Easy={easyBlocks}/100");
            Assert.That(hardBlocks, Is.GreaterThanOrEqualTo(50), $"Hard blocked {hardBlocks}/100");
            Assert.That(normalBlocks, Is.GreaterThanOrEqualTo(25), $"Normal blocked {normalBlocks}/100");
            Assert.That(easyBlocks, Is.LessThanOrEqualTo(30), $"Easy blocked {easyBlocks}/100");
        }

        // Test 6
        [Test]
        public void GuardWaitVsJumpInAirHeavy_50Trials_BlocksMuchLessThanTest5ButGreaterThanZero()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet(300, 400, 300);
            int hardGuardRate = CountGuardWaitBlocks(moves, CpuProfile.Hard, 100, 21001u);

            int blocked = 0;
            int hit = 0;
            int antiAired = 0;

            for (int i = 0; i < 50; i++)
            {
                Match match = new Match(moves, moves, MatchRules.Training);
                match.State.P1 = new FighterState(0, 0, true);
                match.State.P2 = new FighterState(1500, 0, false);
                CpuController cpu = new CpuController(2, CpuProfile.Hard, seed: 24001u + (uint)(i * 151));
                cpu.ForceGuardWait(45);

                // P1 nhảy tới và tung Không Mạnh sâu khi đang rơi gần đối thủ.
                bool pressedAirHeavy = false;
                for (int t = 1; t <= 48; t++)
                {
                    FrameInput p1In = default;
                    if (t == 1)
                    {
                        p1In = new FrameInput(InputButtons.Up | InputButtons.Right);
                    }
                    else if (!pressedAirHeavy &&
                             match.State.P1.Action == FighterAction.Airborne &&
                             match.State.P1.VelY < 0 &&
                             match.State.P1.Y <= 1300)
                    {
                        pressedAirHeavy = true;
                        p1In = new FrameInput(InputButtons.Heavy);
                    }

                    FrameInput p2In = cpu.ComputeInput(match.State);
                    match.Tick(p1In, p2In);

                    if (TestMatchHelpers.HasEvent(match, CombatEventType.Blocked))
                    {
                        blocked++;
                        break;
                    }

                    if (match.State.P1.Action == FighterAction.AirHitstun)
                    {
                        antiAired++;
                        break;
                    }

                    if (TestMatchHelpers.HasEvent(match, CombatEventType.Hit) && match.State.P2.Action == FighterAction.Hitstun)
                    {
                        hit++;
                        break;
                    }
                }
            }

            TestContext.WriteLine($"[TASK-014 Test 6] GuardWait vs deep AirHeavy (50 trials): blocked={blocked}, hit={hit}, antiAired={antiAired}; Test5 Hard={hardGuardRate}%");
            Assert.That(blocked, Is.GreaterThan(0), "CPU should switch to standing guard on some jump-ins");
            Assert.That(blocked * 2, Is.LessThan(hardGuardRate), $"Jump-in block rate ({blocked * 2}%) should be clearly lower than Test 5 ({hardGuardRate}%)");
        }

        // Test 7
        [Test]
        public void GuardWaitLosesToThrow_HardGuardWaitingGetsGrabbed()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet(300, 400, 300);
            Match match = new Match(moves, moves, MatchRules.Training);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(650, 0, false);

            // Tạo máy Khó đang đỡ chờ (TechChance = 0 để kiểm tra thuần việc đỡ chờ bị ném bắt được).
            CpuProfile guardHardNoTech = new CpuProfile(
                CpuDifficulty.Hard, 9, 85, 90, 75, 85, techChance: 0, comboDepth: 4, guardChance: 65, guardAfterBlockChance: 80);
            CpuController cpu = new CpuController(2, guardHardNoTech, seed: 25001u);
            cpu.ForceGuardWait(30);

            bool grabbed = false;
            for (int t = 1; t <= 40; t++)
            {
                FrameInput p1In = t == 1 ? new FrameInput(InputButtons.Light | InputButtons.Medium) : default;
                FrameInput p2In = cpu.ComputeInput(match.State);
                match.Tick(p1In, p2In);

                if (TestMatchHelpers.HasEvent(match, CombatEventType.ThrowGrab))
                {
                    grabbed = true;
                }
            }

            Assert.That(grabbed, Is.True);
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - CombatConfig.ThrowDamage));
        }

        // Test 8
        [Test]
        public void GuardAfterBlockstun_100LightThenLightOnFirstFreeTick_HardBlocksSecondAtLeast60Times()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet(300, 400, 300);
            int secondBlocked = 0;

            for (int i = 0; i < 100; i++)
            {
                Match match = new Match(moves, moves, MatchRules.Training);
                match.State.P1 = new FighterState(0, 0, true);
                match.State.P2 = new FighterState(600, 0, false);
                CpuController cpu = new CpuController(2, CpuProfile.Hard, seed: 26001u + (uint)(i * 113));

                // Ép P2 đỡ đòn Nhẹ đầu tiên (dùng đứng/ngồi đỡ).
                FrameInput guard = new FrameInput(InputButtons.Right | InputButtons.Down);
                match.Tick(new FrameInput(InputButtons.Light), guard);
                for (int t = 2; t <= 4; t++)
                {
                    match.Tick(default, guard);
                }

                Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun), $"Trial {i}");

                // Đưa P1 sát lại nếu cần để Nhẹ thứ 2 chắc chắn trong tầm sau BlockPushback 500?
                // (Light Pushback trên đỡ = 500 -> 600 + 500 = 1100 > tầm 949 của Light! Kéo P1 vào 600 sau pushback để kiểm tra riêng việc giữ đỡ).
                bool secondPressed = false;
                bool blockedSecond = false;
                for (int t = 0; t < 40; t++)
                {
                    if (!secondPressed &&
                        match.State.HitstopTicks == 0 &&
                        match.State.P1.Action == FighterAction.Standing)
                    {
                        FighterState p1Close = match.State.P1;
                        p1Close.X = match.State.P2.X - 600;
                        match.State.P1 = p1Close;
                        secondPressed = true;
                    }

                    FrameInput p1In = secondPressed && match.State.P1.Action == FighterAction.Standing
                        ? new FrameInput(InputButtons.Light)
                        : default;
                    FrameInput p2In = cpu.ComputeInput(match.State);
                    match.Tick(p1In, p2In);

                    if (secondPressed && TestMatchHelpers.HasEvent(match, CombatEventType.Blocked))
                    {
                        blockedSecond = true;
                        break;
                    }

                    if (secondPressed && TestMatchHelpers.HasEvent(match, CombatEventType.Hit))
                    {
                        break;
                    }
                }

                if (blockedSecond)
                {
                    secondBlocked++;
                }
            }

            TestContext.WriteLine($"[TASK-014 Test 8] GuardAfterBlockstun Hard blocked 2nd Light: {secondBlocked}/100");
            Assert.That(secondBlocked, Is.GreaterThanOrEqualTo(60), $"Hard blocked 2nd Light {secondBlocked}/100");
        }

        // Test 9
        [Test]
        public void NotStuckGuarding_IdleP1AtDistance1000For1200Ticks_HardStillAttacksAndHits()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet(300, 400, 300);
            Match match = new Match(moves, moves, MatchRules.Training);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(1000, 0, false);
            CpuController cpu = new CpuController(2, CpuProfile.Hard, seed: 27001u);

            bool hitP1 = false;
            for (int t = 0; t < 1200; t++)
            {
                FrameInput p2In = cpu.ComputeInput(match.State);
                match.Tick(default, p2In);
                if (TestMatchHelpers.HasEvent(match, CombatEventType.Hit) || TestMatchHelpers.HasEvent(match, CombatEventType.ThrowLand))
                {
                    hitP1 = true;
                    break;
                }
            }

            Assert.That(hitP1, Is.True);
        }

        // Test 11 (Determinism with GuardWait & GuardAfterBlockChance)
        [Test]
        public void Deterministic3000TicksWithGuardWait_NormalCpuSeed12345_IdenticalRunsAndMidMatchClone()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[3000];
            for (int i = 0; i < 3000; i++)
            {
                p1Inputs[i] = NextRandomP1Input(rng);
            }

            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet(300, 400, 300);
            Match matchA = new Match(moves, moves, MatchRules.Versus);
            Match matchB = new Match(moves, moves, MatchRules.Versus);
            CpuController cpuA = new CpuController(2, CpuProfile.Normal, seed: 28001u);
            CpuController cpuB = new CpuController(2, CpuProfile.Normal, seed: 28001u);
            CpuController clonedCpu = null;
            Match clonedMatch = null;

            for (int tick = 0; tick < 3000; tick++)
            {
                if (tick == 1500)
                {
                    clonedCpu = cpuA.Clone();
                    clonedMatch = new Match(moves, moves, MatchRules.Versus);
                    TestMatchHelpers.CopyMatchState(matchA.State, clonedMatch.State);
                }

                FrameInput p2A = cpuA.ComputeInput(matchA.State);
                FrameInput p2B = cpuB.ComputeInput(matchB.State);
                Assert.That(p2A.Buttons, Is.EqualTo(p2B.Buttons), $"Tick {tick + 1} input");

                if (clonedCpu != null)
                {
                    FrameInput p2Clone = clonedCpu.ComputeInput(clonedMatch.State);
                    Assert.That(p2Clone.Buttons, Is.EqualTo(p2A.Buttons), $"Cloned tick {tick + 1} input");
                    clonedMatch.Tick(p1Inputs[tick], p2Clone);
                }

                matchA.Tick(p1Inputs[tick], p2A);
                matchB.Tick(p1Inputs[tick], p2B);

                Assert.That(matchA.Events.Count, Is.EqualTo(matchB.Events.Count), $"Tick {tick + 1} events");
                for (int e = 0; e < matchA.Events.Count; e++)
                {
                    Assert.That(matchA.Events[e], Is.EqualTo(matchB.Events[e]), $"Tick {tick + 1} event {e}");
                }
            }

            Assert.That(matchA.State.P1.X, Is.EqualTo(matchB.State.P1.X));
            Assert.That(matchA.State.P2.X, Is.EqualTo(matchB.State.P2.X));
            Assert.That(matchA.State.P1.Health, Is.EqualTo(matchB.State.P1.Health));
            Assert.That(matchA.State.P2.Health, Is.EqualTo(matchB.State.P2.Health));
            Assert.That(cpuA.RngState, Is.EqualTo(cpuB.RngState));
        }

    }
}
