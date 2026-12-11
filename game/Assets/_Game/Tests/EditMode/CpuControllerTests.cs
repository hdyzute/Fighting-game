using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class CpuControllerTests
    {
        private const InputButtons AttackButtonsMask =
            InputButtons.Light | InputButtons.Medium | InputButtons.Heavy | InputButtons.Special | InputButtons.Super;

        private static MoveSet CreateFullMoveSet(int crouchHeavyBlockPushback = 1000)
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
                hitLevel: HitLevel.Low, blockstun: 18, blockHitstop: 9, blockPushback: crouchHeavyBlockPushback,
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
                hitLevel: HitLevel.Mid, blockstun: 16, blockHitstop: 9, blockPushback: 800,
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
        public void Deterministic3000Ticks_NormalCpuVsRandomP1_IdenticalRunsAndMidMatchClone()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[3000];
            for (int i = 0; i < 3000; i++)
            {
                p1Inputs[i] = NextRandomP1Input(rng);
            }

            MoveSet moves = CreateFullMoveSet();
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
                    CopyStateForReplay(matchA.State, clonedMatch.State);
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

            AssertStatesEqual(matchA.State, matchB.State);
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

            MoveSet moves = CreateFullMoveSet();
            Match withCpu = CreateTrainingMatch(moves);
            CpuController cpu = new CpuController(2, CpuProfile.Hard, seed: 4242u);

            for (int tick = 0; tick < 600; tick++)
            {
                MatchState beforeCall = withCpu.State.Clone();
                FrameInput p2 = cpu.ComputeInput(withCpu.State);
                // ComputeInput không được làm thay đổi MatchState.
                AssertStatesEqual(withCpu.State, beforeCall);

                recordedP2[tick] = p2;
                withCpu.Tick(p1Inputs[tick], p2);
            }

            Match replay = CreateTrainingMatch(moves);
            for (int tick = 0; tick < 600; tick++)
            {
                replay.Tick(p1Inputs[tick], recordedP2[tick]);
            }

            AssertStatesEqual(withCpu.State, replay.State);
        }

        // Test 3
        [Test]
        public void ReactionTime_HardCpuDoesNotChangeInputBeforeTick9AfterP1StartsHeavy()
        {
            MoveSet moves = CreateFullMoveSet();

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

        // Test 6
        [Test]
        public void Punish_50BlockedMinus8Sweeps_HardPunishesBeforeP1RecoversAtLeast30Times()
        {
            // Dùng đúng số thật của Ngồi Mạnh sau TASK-014 (BlockPushback = 400, -8 khi bị đỡ).
            MoveSet moves = CreateFullMoveSet(crouchHeavyBlockPushback: 400);
            int punishCount = 0;

            for (int trial = 0; trial < 50; trial++)
            {
                Match match = CreateTrainingMatch(moves);
                match.State.P1 = new FighterState(0, 0, true);
                match.State.P2 = new FighterState(600, 0, false);
                CpuController cpu = new CpuController(2, CpuProfile.Hard, seed: 7001u + (uint)(trial * 97));

                // Cho P1 ra Ngồi Mạnh (-8) và ép P2 đỡ đòn này rồi giao quyền cho máy phản ứng phạt.
                FrameInput p1Start = new FrameInput(InputButtons.Down | InputButtons.Heavy);
                FrameInput p1Hold = new FrameInput(InputButtons.Down);
                FrameInput forceBlock = new FrameInput(InputButtons.Right | InputButtons.Down);

                for (int t = 1; t <= 10; t++)
                {
                    match.Tick(t == 1 ? p1Start : p1Hold, forceBlock);
                }

                Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun), $"Trial {trial}");

                bool punishedBeforeFree = false;
                for (int t = 0; t < 45; t++)
                {
                    bool p1StillRecovering = match.State.P1.Action == FighterAction.Attacking;
                    FrameInput p2In = cpu.ComputeInput(match.State);
                    match.Tick(default, p2In);

                    if (p1StillRecovering && HasEvent(match, CombatEventType.Hit) && match.State.P1.Action == FighterAction.Hitstun)
                    {
                        punishedBeforeFree = true;
                        break;
                    }

                    if (match.State.HitstopTicks == 0 && match.State.P1.Action == FighterAction.Standing)
                    {
                        break;
                    }
                }

                if (punishedBeforeFree)
                {
                    punishCount++;
                }
            }

            Assert.That(punishCount, Is.GreaterThanOrEqualTo(30), $"Hard punished {punishCount}/50");
        }

        // Test 7
        [Test]
        public void Combo_HardReaches4HitsAtLeast80PercentOf30Trials_EasyNeverExceeds1Hit()
        {
            MoveSet moves = CreateFullMoveSet();

            int hardFourPlus = 0;
            for (int trial = 0; trial < 30; trial++)
            {
                int maxCombo = RunComboAfterLightHit(moves, CpuProfile.Hard, meter: 0, seed: 8001u + (uint)(trial * 31), out _);
                if (maxCombo >= 4)
                {
                    hardFourPlus++;
                }
            }

            Assert.That(hardFourPlus, Is.GreaterThanOrEqualTo(24), $"Hard 4-hit combos: {hardFourPlus}/30");

            for (int trial = 0; trial < 30; trial++)
            {
                int maxCombo = RunComboAfterLightHit(moves, CpuProfile.Easy, meter: 0, seed: 9001u + (uint)(trial * 31), out _);
                Assert.That(maxCombo, Is.LessThanOrEqualTo(1), $"Easy exceeded 1 hit on trial {trial}");
            }
        }

        // Test 8
        [Test]
        public void SuperFinisher_HardWithFullMeter_30Combos_UsesSuperAndSpendsMeter()
        {
            MoveSet moves = CreateFullMoveSet();
            int superFinishes = 0;

            for (int trial = 0; trial < 30; trial++)
            {
                RunComboAfterLightHit(moves, CpuProfile.Hard, meter: CombatConfig.MaxMeter, seed: 10001u + (uint)(trial * 53), out bool usedSuperAndZeroMeter);
                if (usedSuperAndZeroMeter)
                {
                    superFinishes++;
                }
            }

            Assert.That(superFinishes, Is.GreaterThanOrEqualTo(1));
        }

        // Test 9
        [Test]
        public void ThrowTech_100Throws_HardTechsBetween40And80_EasyAtMost25()
        {
            int hardTechs = CountThrowTechs(CpuProfile.Hard, throws: 100, baseSeed: 11001u);
            int easyTechs = CountThrowTechs(CpuProfile.Easy, throws: 100, baseSeed: 12001u);

            Assert.That(hardTechs, Is.InRange(40, 80), $"Hard teched {hardTechs}/100");
            Assert.That(easyTechs, Is.LessThanOrEqualTo(25), $"Easy teched {easyTechs}/100");
        }

        // Test 10
        [Test]
        public void NotPassive_IdleP1AtCenterFor1200Ticks_EveryDifficultyHitsP1AndDoesNotCampCorner()
        {
            MoveSet moves = CreateFullMoveSet();
            CpuProfile[] profiles = { CpuProfile.Easy, CpuProfile.Normal, CpuProfile.Hard };

            foreach (CpuProfile profile in profiles)
            {
                Match match = CreateTrainingMatch(moves);
                match.State.P1 = new FighterState(0, 0, true);
                match.State.P2 = new FighterState(2600, 0, false);
                CpuController cpu = new CpuController(2, profile, seed: 13001u);

                bool hitP1 = false;
                int ticksNearEdge = 0;

                for (int t = 0; t < 1200; t++)
                {
                    FrameInput p2In = cpu.ComputeInput(match.State);
                    match.Tick(default, p2In);

                    if (HasEvent(match, CombatEventType.Hit) || HasEvent(match, CombatEventType.ThrowLand))
                    {
                        hitP1 = true;
                    }

                    if (Math.Abs(match.State.P2.X) >= 7000)
                    {
                        ticksNearEdge++;
                    }
                }

                Assert.That(hitP1, Is.True, $"{profile.Difficulty} never hit idle P1");
                Assert.That(ticksNearEdge, Is.LessThan(600), $"{profile.Difficulty} camped corner ({ticksNearEdge} ticks)");
            }
        }

        // Test 11
        [Test]
        public void CpuVsCpu_HardP1VsNormalP2InVersus_ReachesMatchEndWithin3Rounds()
        {
            MoveSet moves = CreateFullMoveSet();
            Match match = CreateVersusMatch(moves);
            CpuController cpu1 = new CpuController(1, CpuProfile.Hard, seed: 14001u);
            CpuController cpu2 = new CpuController(2, CpuProfile.Normal, seed: 15001u);

            int maxTicks = 3 * (MatchRules.Versus.RoundTimeTicks + MatchRules.Versus.IntroTicks + MatchRules.Versus.RoundEndTicks + 200);
            bool finished = false;

            for (int tick = 0; tick < maxTicks; tick++)
            {
                FrameInput p1In = cpu1.ComputeInput(match.State);
                FrameInput p2In = cpu2.ComputeInput(match.State);
                match.Tick(p1In, p2In);

                if (match.State.Phase == MatchPhase.MatchEnd)
                {
                    finished = true;
                    break;
                }
            }

            Assert.That(finished, Is.True, $"CPU vs CPU did not reach MatchEnd within {maxTicks} ticks");
        }

        // Test 12
        [Test]
        public void NoAttacksWhileDownOrSuperFreeze_EmptyInputDuringIntroRoundEndAndMatchEnd()
        {
            MoveSet moves = CreateFullMoveSet();
            Match match = CreateVersusMatch(moves);
            CpuController cpu = new CpuController(2, CpuProfile.Hard, seed: 16001u);

            // 1. Trong Intro: mọi tick phải trả phím trống.
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Intro));
            for (int i = 0; i < match.Rules.IntroTicks; i++)
            {
                FrameInput p2In = cpu.ComputeInput(match.State);
                Assert.That(p2In.Buttons, Is.EqualTo(InputButtons.None), $"Intro tick {i}");
                match.Tick(default, p2In);
            }

            // 2. Trong SuperFreeze: không bấm đòn.
            FighterState p1 = new FighterState(0, 0, true);
            p1.Meter = CombatConfig.MaxMeter;
            match.State.P1 = p1;
            match.State.P2 = new FighterState(2000, 0, false);
            match.Tick(new FrameInput(InputButtons.Super), default);
            Assert.That(match.State.SuperFreezeTicks, Is.EqualTo(40));

            for (int f = 0; f < 40; f++)
            {
                FrameInput p2In = cpu.ComputeInput(match.State);
                Assert.That(p2In.Buttons & AttackButtonsMask, Is.EqualTo(InputButtons.None), $"SuperFreeze tick {f}");
                match.Tick(default, p2In);
            }

            // 3. Đang KnockedDown (ngã thường): không bấm đòn.
            FighterState p2Down = new FighterState(2000, 0, false);
            p2Down.Action = FighterAction.KnockedDown;
            p2Down.ActionTick = 1;
            p2Down.KnockdownDuration = 50;
            match.State.P2 = p2Down;
            for (int k = 0; k < 20; k++)
            {
                FrameInput p2In = cpu.ComputeInput(match.State);
                Assert.That(p2In.Buttons & AttackButtonsMask, Is.EqualTo(InputButtons.None), $"KnockedDown tick {k}");
                match.Tick(default, p2In);
            }

            // 4. Đưa sang K.O. (KoLaunched + RoundEnd) và MatchEnd: không bao giờ tạo phím.
            match.State.P1RoundWins = 1;
            match.State.P1 = new FighterState(0, 0, true);
            FighterState p2Low = new FighterState(600, 0, false);
            p2Low.Health = 300;
            match.State.P2 = p2Low;

            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(default, default);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.RoundEnd));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KoLaunched));

            bool sawMatchEnd = false;
            for (int i = 0; i < 250; i++)
            {
                FrameInput p2In = cpu.ComputeInput(match.State);
                Assert.That(p2In.Buttons, Is.EqualTo(InputButtons.None), $"Post-KO tick {i} ({match.State.Phase})");
                match.Tick(default, p2In);
                if (match.State.Phase == MatchPhase.MatchEnd)
                {
                    sawMatchEnd = true;
                }
            }

            Assert.That(sawMatchEnd, Is.True);
        }

        private static int CountBlocksAgainstCrouchLight(CpuProfile profile, int attempts, uint baseSeed)
        {
            MoveSet moves = CreateFullMoveSet();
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

                    if (HasEvent(match, CombatEventType.Blocked))
                    {
                        wasBlocked = true;
                        break;
                    }

                    if (HasEvent(match, CombatEventType.Hit))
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
            MoveSet moves = CreateFullMoveSet();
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

                if (HasEvent(match, CombatEventType.SuperActivated))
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
            MoveSet moves = CreateFullMoveSet();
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
                    if (HasEvent(match, CombatEventType.ThrowTech))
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

        private static void CopyStateForReplay(MatchState src, MatchState dst)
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

        private static void AssertStatesEqual(MatchState a, MatchState b)
        {
            Assert.That(a.Tick, Is.EqualTo(b.Tick));
            Assert.That(a.Phase, Is.EqualTo(b.Phase));
            Assert.That(a.PhaseTick, Is.EqualTo(b.PhaseTick));
            Assert.That(a.RoundNumber, Is.EqualTo(b.RoundNumber));
            Assert.That(a.P1RoundWins, Is.EqualTo(b.P1RoundWins));
            Assert.That(a.P2RoundWins, Is.EqualTo(b.P2RoundWins));
            Assert.That(a.TimerTicks, Is.EqualTo(b.TimerTicks));
            Assert.That(a.HitstopTicks, Is.EqualTo(b.HitstopTicks));
            Assert.That(a.SuperFreezeTicks, Is.EqualTo(b.SuperFreezeTicks));
            Assert.That(a.P1.X, Is.EqualTo(b.P1.X));
            Assert.That(a.P1.Y, Is.EqualTo(b.P1.Y));
            Assert.That(a.P1.Health, Is.EqualTo(b.P1.Health));
            Assert.That(a.P1.Meter, Is.EqualTo(b.P1.Meter));
            Assert.That(a.P1.Action, Is.EqualTo(b.P1.Action));
            Assert.That(a.P2.X, Is.EqualTo(b.P2.X));
            Assert.That(a.P2.Y, Is.EqualTo(b.P2.Y));
            Assert.That(a.P2.Health, Is.EqualTo(b.P2.Health));
            Assert.That(a.P2.Meter, Is.EqualTo(b.P2.Meter));
            Assert.That(a.P2.Action, Is.EqualTo(b.P2.Action));
        }
    }
}
