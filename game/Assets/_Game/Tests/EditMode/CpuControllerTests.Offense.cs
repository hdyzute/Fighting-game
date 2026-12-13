using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class CpuControllerTests
    {

        // Test 6
        [Test]
        public void Punish_50BlockedMinus8Sweeps_HardPunishesBeforeP1RecoversAtLeast30Times()
        {
            // Dùng đúng số thật của Ngồi Mạnh sau TASK-014 (BlockPushback = 400, -8 khi bị đỡ).
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet(crouchHeavyBlockPushback: 400);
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

                    if (p1StillRecovering && TestMatchHelpers.HasEvent(match, CombatEventType.Hit) && match.State.P1.Action == FighterAction.Hitstun)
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
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();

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
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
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
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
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

                    if (TestMatchHelpers.HasEvent(match, CombatEventType.Hit) || TestMatchHelpers.HasEvent(match, CombatEventType.ThrowLand))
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
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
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
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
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

    }
}
