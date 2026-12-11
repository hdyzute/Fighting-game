using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class PunishAndGuardWaitTests
    {
        private static MoveSet CreateUpdatedMoveSet()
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
                hitLevel: HitLevel.Mid, blockstun: 17, blockHitstop: 9, blockPushback: 300);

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
                hitLevel: HitLevel.Low, blockstun: 18, blockHitstop: 9, blockPushback: 400,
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

            MoveData projectile = new MoveData(
                startup: 12, active: 1, recovery: 32,
                damage: 600, hitstun: 20, hitstop: 8, pushback: 400,
                hitbox: new Box(500, 900, 400, 400),
                hitLevel: HitLevel.Mid, blockstun: 18, blockHitstop: 6, blockPushback: 500,
                knockdown: false,
                projectileSpawnTick: 12,
                projectileSpawnOffsetX: 500,
                projectileSpawnY: 900,
                projectileWidth: 400,
                projectileHeight: 400,
                projectileSpeed: 90);

            MoveData rush = new MoveData(
                startup: 14, active: 4, recovery: 22,
                damage: 800, hitstun: 0, hitstop: 11, pushback: 700,
                hitbox: new Box(400, 700, 600, 500),
                hitLevel: HitLevel.Mid, blockstun: 16, blockHitstop: 9, blockPushback: 300,
                knockdown: true,
                forwardSpeed: 100,
                forwardStartTick: 3,
                forwardEndTick: 17);

            MoveData antiAir = new MoveData(
                startup: 4, active: 8, recovery: 30,
                damage: 1000, hitstun: 0, hitstop: 12, pushback: 500,
                hitbox: new Box(300, 600, 500, 1400),
                hitLevel: HitLevel.Mid, blockstun: 15, blockHitstop: 8, blockPushback: 600,
                knockdown: true,
                invulnerableTicks: 6);

            MoveData super = new MoveData(
                startup: 4, active: 12, recovery: 40,
                damage: 2500, hitstun: 0, hitstop: 20, pushback: 1000,
                hitbox: new Box(1650, 500, 2700, 900),
                hitLevel: HitLevel.Mid, blockstun: 30, blockHitstop: 12, blockPushback: 1200,
                knockdown: true,
                invulnerableTicks: 8);

            return new MoveSet(
                light, medium, heavy,
                crouchLight, crouchMedium, crouchHeavy,
                airLight, airMedium, airHeavy,
                projectile, rush, antiAir, super);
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

        // Test 1
        [Test]
        public void PunishHeavy_At600Blocked_CrouchLightHitsBeforeP1Recovers_AdvantageStillMinus6()
        {
            MoveSet moves = CreateUpdatedMoveSet();

            // Kiểm tra lợi thế khi bị đỡ vẫn đúng -6.
            Assert.That(MeasureBlockAdvantage(moves, 600, new FrameInput(InputButtons.Heavy), default), Is.EqualTo(-6));

            // Kiểm tra phạt bằng Ngồi Nhẹ ở tick đầu P2 tự do trúng trước khi P1 tự do.
            bool punished = ExecuteBlockPunish(
                moves,
                startDist: 600,
                p1Attack: new FrameInput(InputButtons.Heavy),
                p1Hold: default,
                p2Punish: new FrameInput(InputButtons.Down | InputButtons.Light),
                out int distAfterBlock);

            Assert.That(distAfterBlock, Is.EqualTo(900));
            Assert.That(punished, Is.True);
        }

        // Test 2
        [Test]
        public void PunishCrouchHeavy_At600Blocked_CrouchMediumHitsBeforeP1Recovers_AdvantageStillMinus8()
        {
            MoveSet moves = CreateUpdatedMoveSet();

            Assert.That(
                MeasureBlockAdvantage(moves, 600, new FrameInput(InputButtons.Down | InputButtons.Heavy), new FrameInput(InputButtons.Down)),
                Is.EqualTo(-8));

            bool punished = ExecuteBlockPunish(
                moves,
                startDist: 600,
                p1Attack: new FrameInput(InputButtons.Down | InputButtons.Heavy),
                p1Hold: new FrameInput(InputButtons.Down),
                p2Punish: new FrameInput(InputButtons.Down | InputButtons.Medium),
                out int distAfterBlock);

            Assert.That(distAfterBlock, Is.EqualTo(1000));
            Assert.That(punished, Is.True);
        }

        // Test 3
        [Test]
        public void PunishRush_From1500_1800_2100Blocked_CrouchMediumHitsBeforeP1Recovers()
        {
            MoveSet moves = CreateUpdatedMoveSet();
            int[] startDistances = { 1500, 1800, 2100 };

            foreach (int startDist in startDistances)
            {
                bool punished = ExecuteBlockPunish(
                    moves,
                    startDist: startDist,
                    p1Attack: new FrameInput(InputButtons.Right | InputButtons.Special),
                    p1Hold: default,
                    p2Punish: new FrameInput(InputButtons.Down | InputButtons.Medium),
                    out int distAfterBlock);

                TestContext.WriteLine($"[TASK-014 Test 3] Rush start={startDist} -> distAfterBlock={distAfterBlock}, punished={punished}");
                Assert.That(punished, Is.True, $"Rush from {startDist} (distAfterBlock={distAfterBlock}) must be punishable by CrouchMedium");
            }
        }

        // Test 4
        [Test]
        public void SpacedHeavy_At1200Blocked_LightAndCrouchLightWhiffOnFirstFreeTick()
        {
            MoveSet moves = CreateUpdatedMoveSet();

            bool lightHit = ExecuteBlockPunish(
                moves,
                startDist: 1200,
                p1Attack: new FrameInput(InputButtons.Heavy),
                p1Hold: default,
                p2Punish: new FrameInput(InputButtons.Light),
                out int distLight);
            Assert.That(distLight, Is.EqualTo(1500));
            Assert.That(lightHit, Is.False);

            bool crouchLightHit = ExecuteBlockPunish(
                moves,
                startDist: 1200,
                p1Attack: new FrameInput(InputButtons.Heavy),
                p1Hold: default,
                p2Punish: new FrameInput(InputButtons.Down | InputButtons.Light),
                out int distCrouchLight);
            Assert.That(distCrouchLight, Is.EqualTo(1500));
            Assert.That(crouchLightHit, Is.False);
        }

        // Test 5
        [Test]
        public void GuardWait_100SpacedCrouchLightsAt800_HardAtLeast50_NormalAtLeast25_EasyAtMost30()
        {
            MoveSet moves = CreateUpdatedMoveSet();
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
            MoveSet moves = CreateUpdatedMoveSet();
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

                    if (HasEvent(match, CombatEventType.Blocked))
                    {
                        blocked++;
                        break;
                    }

                    if (match.State.P1.Action == FighterAction.AirHitstun)
                    {
                        antiAired++;
                        break;
                    }

                    if (HasEvent(match, CombatEventType.Hit) && match.State.P2.Action == FighterAction.Hitstun)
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
            MoveSet moves = CreateUpdatedMoveSet();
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

                if (HasEvent(match, CombatEventType.ThrowGrab))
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
            MoveSet moves = CreateUpdatedMoveSet();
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

                    if (secondPressed && HasEvent(match, CombatEventType.Blocked))
                    {
                        blockedSecond = true;
                        break;
                    }

                    if (secondPressed && HasEvent(match, CombatEventType.Hit))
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
            MoveSet moves = CreateUpdatedMoveSet();
            Match match = new Match(moves, moves, MatchRules.Training);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(1000, 0, false);
            CpuController cpu = new CpuController(2, CpuProfile.Hard, seed: 27001u);

            bool hitP1 = false;
            for (int t = 0; t < 1200; t++)
            {
                FrameInput p2In = cpu.ComputeInput(match.State);
                match.Tick(default, p2In);
                if (HasEvent(match, CombatEventType.Hit) || HasEvent(match, CombatEventType.ThrowLand))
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

            MoveSet moves = CreateUpdatedMoveSet();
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
                    CopyState(matchA.State, clonedMatch.State);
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

        private static int CountGuardWaitBlocks(MoveSet moves, CpuProfile profile, int attempts, uint baseSeed)
        {
            int blocked = 0;

            for (int i = 0; i < attempts; i++)
            {
                Match match = new Match(moves, moves, MatchRules.Training);
                match.State.P1 = new FighterState(0, 0, true);
                match.State.P2 = new FighterState(800, 0, false);
                CpuController cpu = new CpuController(2, profile, seed: baseSeed + (uint)(i * 137));

                // Cho máy 1 tick chọn kế hoạch trung lập ở cự ly 800 trước khi P1 bấm Ngồi Nhẹ.
                FrameInput p2First = cpu.ComputeInput(match.State);
                match.Tick(default, p2First);
                // Nếu máy chọn đánh luôn thì P1 lùi ra chưa ra đòn? Không: P1 vẫn bấm Ngồi Nhẹ ngay tick sau.
                for (int t = 1; t <= 6; t++)
                {
                    FrameInput p1In = t == 1
                        ? new FrameInput(InputButtons.Down | InputButtons.Light)
                        : new FrameInput(InputButtons.Down);
                    FrameInput p2In = cpu.ComputeInput(match.State);
                    match.Tick(p1In, p2In);

                    if (HasEvent(match, CombatEventType.Blocked))
                    {
                        blocked++;
                        break;
                    }

                    if (HasEvent(match, CombatEventType.Hit))
                    {
                        break;
                    }
                }
            }

            return blocked;
        }

        private static int MeasureBlockAdvantage(MoveSet moves, int startDist, FrameInput p1Attack, FrameInput p1Hold)
        {
            Match match = new Match(moves, moves, MatchRules.Training);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(startDist, 0, false);
            FrameAdvantageTracker tracker = new FrameAdvantageTracker();
            FrameInput guard = new FrameInput(InputButtons.Right | InputButtons.Down);

            for (int t = 1; t <= 100; t++)
            {
                match.Tick(t == 1 ? p1Attack : p1Hold, guard);
                tracker.Observe(match.State, match.Events);
                if (tracker.Latest.HasValue)
                {
                    return tracker.Latest.Advantage;
                }
            }

            Assert.Fail("Block advantage was not recorded.");
            return 0;
        }

        private static bool ExecuteBlockPunish(
            MoveSet moves,
            int startDist,
            FrameInput p1Attack,
            FrameInput p1Hold,
            FrameInput p2Punish,
            out int distAfterBlock)
        {
            Match match = new Match(moves, moves, MatchRules.Training);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(startDist, 0, false);
            FrameInput guard = new FrameInput(InputButtons.Right | InputButtons.Down);

            bool blocked = false;
            for (int t = 1; t <= 25; t++)
            {
                match.Tick(t == 1 ? p1Attack : p1Hold, guard);
                if (HasEvent(match, CombatEventType.Blocked))
                {
                    blocked = true;
                    break;
                }
            }

            Assert.That(blocked, Is.True, $"Move from {startDist} should be blocked");

            // Chờ hết hitstop và Blockstun (tới đúng tick P2 tự do).
            for (int t = 0; t < 40; t++)
            {
                if (match.State.HitstopTicks == 0 && match.State.P2.Action != FighterAction.Blockstun)
                {
                    break;
                }

                match.Tick(default, guard);
            }

            distAfterBlock = Math.Abs(match.State.P2.X - match.State.P1.X);
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Standing).Or.EqualTo(FighterAction.Crouching));

            // Đúng tick đầu P2 tự do: P2 bấm đòn phạt.
            bool punishedBeforeP1Free = false;
            for (int t = 1; t <= 20; t++)
            {
                bool p1StillInAttack = match.State.P1.Action == FighterAction.Attacking;
                match.Tick(default, t == 1 ? p2Punish : default);

                if (p1StillInAttack && HasEvent(match, CombatEventType.Hit) && match.State.P1.Action == FighterAction.Hitstun)
                {
                    punishedBeforeP1Free = true;
                    break;
                }
            }

            return punishedBeforeP1Free;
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

        private static void CopyState(MatchState src, MatchState dst)
        {
            dst.Tick = src.Tick;
            dst.P1 = src.P1;
            dst.P2 = src.P2;
            dst.P1InputHistory = src.P1InputHistory.Clone();
            dst.P2InputHistory = src.P2InputHistory.Clone();
            dst.HitstopTicks = src.HitstopTicks;
            dst.SuperFreezeTicks = src.SuperFreezeTicks;
            dst.SuperFreezeCaster = src.SuperFreezeCaster;
            dst.P1Projectile = src.P1Projectile;
            dst.P2Projectile = src.P2Projectile;
            dst.Phase = src.Phase;
            dst.RoundNumber = src.RoundNumber;
            dst.P1RoundWins = src.P1RoundWins;
            dst.P2RoundWins = src.P2RoundWins;
            dst.TimerTicks = src.TimerTicks;
            dst.PhaseTick = src.PhaseTick;
            dst.IsRoundOver = src.IsRoundOver;
            dst.RoundWinner = src.RoundWinner;
            dst.MatchWinner = src.MatchWinner;
            dst.TrainingFreeTicks = src.TrainingFreeTicks;
        }
    }
}
