using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class ComboAndChainCancelTests
    {

        private static Match CreateTrainingMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? TestMatchHelpers.CreateNineMoveSet();
            return new Match(m, m, MatchRules.Training);
        }

        private static FrameInput NextRandomComboInput(Random rng)
        {
            InputButtons buttons = InputButtons.None;

            int horiz = rng.Next(4);
            if (horiz == 1) buttons |= InputButtons.Left;
            else if (horiz == 2) buttons |= InputButtons.Right;

            int vert = rng.Next(5);
            if (vert == 1) buttons |= InputButtons.Up;
            else if (vert == 2 || vert == 3) buttons |= InputButtons.Down;

            // Tần suất bấm đòn cao hơn để kích hoạt nhiều tình huống hủy đòn.
            int atk = rng.Next(5);
            if (atk == 1) buttons |= InputButtons.Light;
            else if (atk == 2) buttons |= InputButtons.Medium;
            else if (atk == 3) buttons |= InputButtons.Heavy;

            return new FrameInput(buttons);
        }

        // Test 1
        [Test]
        public void StandingCombo_LightMediumHeavyAt600_All3HitWithScaling300_600_720_Total1620()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);

            // Đòn 1: Nhẹ (startup 4 -> trúng tick 4).
            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(default, default);

            Assert.That(match.State.P2.ComboCount, Is.EqualTo(1));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 300));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(300));
            Assert.That(match.State.HitstopTicks, Is.EqualTo(7));

            // 7 tick hitstop của Nhẹ: bấm Vừa ở tick thứ 3 của hitstop.
            for (int h = 1; h <= 7; h++)
            {
                FrameInput p1 = h == 3 ? new FrameInput(InputButtons.Medium) : default;
                match.Tick(p1, default);
            }

            // Vừa bắt đầu tick đầu sau hitstop và trúng ở tick thứ 7 (startup 7).
            for (int i = 1; i <= 7; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P2.ComboCount, Is.EqualTo(2));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 300 - 600));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(900));
            Assert.That(match.State.HitstopTicks, Is.EqualTo(9));

            // 9 tick hitstop của Vừa: bấm Mạnh ở tick thứ 3 của hitstop.
            for (int h = 1; h <= 9; h++)
            {
                FrameInput p1 = h == 3 ? new FrameInput(InputButtons.Heavy) : default;
                match.Tick(p1, default);
            }

            // Mạnh bắt đầu tick đầu sau hitstop và trúng ở tick thứ 11 (startup 11).
            for (int i = 1; i <= 11; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P2.ComboCount, Is.EqualTo(3));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 300 - 600 - 720));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(1620));
        }

        // Test 2
        [Test]
        public void CrouchingCombo_CrouchLightMediumHeavyAt600_All3Hit_Knockdown_Total1520()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);

            FrameInput down = new FrameInput(InputButtons.Down);

            // Đòn 1: Ngồi Nhẹ (250).
            match.Tick(new FrameInput(InputButtons.Down | InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(down, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(1));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(250));

            // Hitstop 7 tick: bấm Xuống + Vừa ở tick 2.
            for (int h = 1; h <= 7; h++)
            {
                FrameInput p1 = h == 2 ? new FrameInput(InputButtons.Down | InputButtons.Medium) : down;
                match.Tick(p1, default);
            }

            // Ngồi Vừa startup 7 -> trúng (550).
            for (int i = 1; i <= 7; i++) match.Tick(down, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(2));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(800));

            // Hitstop 9 tick: bấm Xuống + Mạnh ở tick 2.
            for (int h = 1; h <= 9; h++)
            {
                FrameInput p1 = h == 2 ? new FrameInput(InputButtons.Down | InputButtons.Heavy) : down;
                match.Tick(p1, default);
            }

            // Ngồi Mạnh startup 10 -> trúng (900 * 80% = 720) và quét ngã.
            for (int i = 1; i <= 10; i++) match.Tick(down, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(3));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(1520));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 1520));
        }

        // Test 3
        [Test]
        public void MixedCombo_StandingLightCancelsIntoCrouchMedium_Hits()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);

            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(default, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(1));

            // Trong hitstop giữ xuống và bấm Vừa -> hủy sang Ngồi Vừa.
            FrameInput down = new FrameInput(InputButtons.Down);
            for (int h = 1; h <= 7; h++)
            {
                FrameInput p1 = h == 2 ? new FrameInput(InputButtons.Down | InputButtons.Medium) : down;
                match.Tick(p1, default);
            }

            match.Tick(down, default);
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.CrouchMedium));
            Assert.That(match.State.P1.CurrentAttackStance, Is.EqualTo(AttackStance.Crouching));
            Assert.That(match.State.P1.ActionTick, Is.EqualTo(1));

            for (int i = 2; i <= 7; i++) match.Tick(down, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(2));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(300 + 550));
        }

        // Test 4
        [Test]
        public void CancelTiming_MediumPressedOnHitstopTick2_StartsOnFirstTickAfterHitstop()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);

            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(default, default);
            Assert.That(match.State.HitstopTicks, Is.EqualTo(7));

            // Bấm Vừa ở tick thứ 2 của hitstop (rồi nhả ngay).
            for (int h = 1; h <= 7; h++)
            {
                FrameInput p1 = h == 2 ? new FrameInput(InputButtons.Medium) : default;
                match.Tick(p1, default);
            }

            Assert.That(match.State.HitstopTicks, Is.EqualTo(0));
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.Light));

            // Tick đầu tiên sau hitstop: Vừa bắt đầu ngay ở ActionTick = 1 và phát AttackStarted.
            match.Tick(default, default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.Medium));
            Assert.That(match.State.P1.ActionTick, Is.EqualTo(1));
            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.AttackStarted), Is.True);
        }

        // Test 5
        [Test]
        public void ExpiredCancelWindow_MediumPressedOnTick9AfterHitstop_DoesNotCancelLight()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);

            // Light trúng tick 4 -> hitstop 7 tick.
            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3 + 7; i++) match.Tick(default, default);

            // 8 tick đầu sau hitstop không bấm gì -> hết cửa sổ 8 tick.
            for (int i = 1; i <= 8; i++)
            {
                match.Tick(default, default);
                Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.Light), $"Post-hitstop tick {i}");
            }

            // Tick thứ 9 sau hitstop: bấm Vừa -> không hủy, Nhẹ chạy tiếp tick cuối (ActionTick = 13).
            match.Tick(new FrameInput(InputButtons.Medium), default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.Light));
            Assert.That(match.State.P1.ActionTick, Is.EqualTo(13));
            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.AttackStarted), Is.False);
        }

        // Test 6
        [Test]
        public void WhiffedLight_MediumPressedDuringRecovery_DoesNotCancel()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(2000, 0, false);

            match.Tick(new FrameInput(InputButtons.Light), default);
            // Chạy tới recovery (tick 7) rồi bấm Vừa -> không hủy.
            for (int tick = 2; tick <= 13; tick++)
            {
                FrameInput p1 = tick == 7 ? new FrameInput(InputButtons.Medium) : default;
                match.Tick(p1, default);
                Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.Light), $"Tick {tick}");
            }
        }

    }
}
