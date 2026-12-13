using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class PunishAndGuardWaitTests
    {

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

                    if (TestMatchHelpers.HasEvent(match, CombatEventType.Blocked))
                    {
                        blocked++;
                        break;
                    }

                    if (TestMatchHelpers.HasEvent(match, CombatEventType.Hit))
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
                if (TestMatchHelpers.HasEvent(match, CombatEventType.Blocked))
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

                if (p1StillInAttack && TestMatchHelpers.HasEvent(match, CombatEventType.Hit) && match.State.P1.Action == FighterAction.Hitstun)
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

        // Test 1
        [Test]
        public void PunishHeavy_At600Blocked_CrouchLightHitsBeforeP1Recovers_AdvantageStillMinus6()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet(300, 400, 300);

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
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet(300, 400, 300);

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
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet(300, 400, 300);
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
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet(300, 400, 300);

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

    }
}
