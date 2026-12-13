using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class ThrowTests
    {

        private static Match CreateTrainingMatch()
        {
            MoveSet m = TestMatchHelpers.CreateNineMoveSet();
            return new Match(m, m, MatchRules.Training);
        }

        private static Match CreateVersusMatch()
        {
            MoveSet m = TestMatchHelpers.CreateNineMoveSet();
            return new Match(m, m, MatchRules.Versus);
        }

        private static FrameInput NextRandomThrowInput(Random rng)
        {
            InputButtons buttons = InputButtons.None;

            int horiz = rng.Next(4);
            if (horiz == 1) buttons |= InputButtons.Left;
            else if (horiz == 2) buttons |= InputButtons.Right;

            int vert = rng.Next(6);
            if (vert == 1) buttons |= InputButtons.Up;
            else if (vert == 2) buttons |= InputButtons.Down;

            int atk = rng.Next(7);
            if (atk == 1) buttons |= InputButtons.Light;
            else if (atk == 2) buttons |= InputButtons.Medium;
            else if (atk == 3) buttons |= InputButtons.Heavy;
            else if (atk == 4) buttons |= InputButtons.Light | InputButtons.Medium; // Ném & gỡ ném

            return new FrameInput(buttons);
        }

        // Test 1
        [Test]
        public void ThrowHit_AtDistance700_GrabsTick5_Deals1200_LandsAtPlus1100_ThrowerAdvantagePlus20()
        {
            Match match = CreateTrainingMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            FrameInput throwBtn = new FrameInput(InputButtons.Light | InputButtons.Medium);

            // Tick 1..4: startup của ThrowAttempt.
            match.Tick(throwBtn, default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.ThrowAttempt));
            for (int tick = 2; tick <= 4; tick++)
            {
                match.Tick(default, default);
                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.ThrowAttempt), $"Tick {tick}");
            }

            // Tick 5: bắt được!
            match.Tick(default, default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Throwing));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Thrown));
            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.ThrowGrab), Is.True);

            // 30 tick hoạt cảnh ném.
            for (int i = 1; i <= 30; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.ThrowLand), Is.True);
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 1200));
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(1));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(1200));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
            Assert.That(match.State.P2.X, Is.EqualTo(match.State.P1.X + 1100));
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.ThrowRecovering));

            // Đo lợi thế khung giữa người ném (bận 30) và người bị ném (nằm 50) -> +20.
            int p1Actionable = -1;
            int p2Actionable = -1;
            for (int t = 1; t <= 60; t++)
            {
                match.Tick(default, default);
                if (p1Actionable < 0 && match.State.P1.Action == FighterAction.Standing) p1Actionable = t;
                if (p2Actionable < 0 && match.State.P2.Action == FighterAction.Standing) p2Actionable = t;
            }

            Assert.That(p1Actionable, Is.EqualTo(31));
            Assert.That(p2Actionable, Is.EqualTo(51));
            Assert.That(p2Actionable - p1Actionable, Is.EqualTo(20));
        }

        // Test 2
        [Test]
        public void ThrowPlink1Tick_LightThenMediumNextTickBecomesThrow_TwoTicksLaterKeepsLight()
        {
            // Nhẹ ở tick t, Vừa ở tick t + 1 -> thay bằng ném.
            Match plinkMatch = CreateTrainingMatch();
            plinkMatch.Tick(new FrameInput(InputButtons.Light), default);
            Assert.That(plinkMatch.State.P1.Action, Is.EqualTo(FighterAction.Attacking));

            plinkMatch.Tick(new FrameInput(InputButtons.Medium), default);
            Assert.That(plinkMatch.State.P1.Action, Is.EqualTo(FighterAction.ThrowAttempt));
            Assert.That(plinkMatch.State.P1.CurrentMove, Is.Null);

            // Nhẹ ở tick t, Vừa ở tick t + 2 -> đòn Nhẹ vẫn chạy, không thành ném.
            Match lateMatch = CreateTrainingMatch();
            lateMatch.Tick(new FrameInput(InputButtons.Light), default);
            lateMatch.Tick(default, default);
            lateMatch.Tick(new FrameInput(InputButtons.Medium), default);
            Assert.That(lateMatch.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(lateMatch.State.P1.CurrentMove, Is.Not.Null);
        }

        // Test 3
        [Test]
        public void ThrowWhiff_AtDistance900_Busy31TicksAndPunishableByLight()
        {
            // Kiểm tra tổng thời gian bận khi ném hụt = đúng 31 tick.
            Match whiffMatch = CreateTrainingMatch();
            whiffMatch.State.P1 = new FighterState(0, 0, true);
            whiffMatch.State.P2 = new FighterState(900, 0, false);

            whiffMatch.Tick(new FrameInput(InputButtons.Light | InputButtons.Medium), default);
            Assert.That(whiffMatch.State.P1.Action, Is.EqualTo(FighterAction.ThrowAttempt));

            for (int tick = 2; tick <= 31; tick++)
            {
                whiffMatch.Tick(default, default);
                Assert.That(whiffMatch.State.P1.Action, Is.EqualTo(FighterAction.ThrowAttempt), $"Whiff tick {tick}");
                Assert.That(TestMatchHelpers.HasEvent(whiffMatch, CombatEventType.ThrowGrab), Is.False);
            }

            // Tick 32: hết bận về Standing.
            whiffMatch.Tick(default, default);
            Assert.That(whiffMatch.State.P1.Action, Is.EqualTo(FighterAction.Standing));

            // Kiểm tra người 2 phạt bằng đòn Nhẹ trong lúc người 1 đang ném hụt -> trúng.
            Match punishMatch = CreateTrainingMatch();
            punishMatch.State.P1 = new FighterState(0, 0, true);
            punishMatch.State.P2 = new FighterState(900, 0, false);

            punishMatch.Tick(new FrameInput(InputButtons.Light | InputButtons.Medium), default);
            for (int i = 0; i < 6; i++) punishMatch.Tick(default, default);

            // P2 bấm Nhẹ (range 949 >= 900) trong lúc P1 đang recovery ném hụt -> trúng.
            punishMatch.Tick(default, new FrameInput(InputButtons.Light));
            for (int i = 0; i < 3; i++) punishMatch.Tick(default, default);
            Assert.That(punishMatch.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth - 300));
            Assert.That(punishMatch.State.P1.Action, Is.EqualTo(FighterAction.Hitstun));
        }

        // Test 4
        [Test]
        public void ThrowBeatsBlock_StandingAndCrouchingGuardBothGetThrown()
        {
            // Đỡ đứng (P2 giữ lùi = Right).
            Match standBlock = CreateTrainingMatch();
            standBlock.State.P1 = new FighterState(0, 0, true);
            standBlock.State.P2 = new FighterState(600, 0, false);
            FrameInput p2Back = new FrameInput(InputButtons.Right);

            standBlock.Tick(new FrameInput(InputButtons.Light | InputButtons.Medium), p2Back);
            for (int i = 0; i < 4; i++) standBlock.Tick(default, p2Back);
            Assert.That(standBlock.State.P2.Action, Is.EqualTo(FighterAction.Thrown));

            // Đỡ ngồi (P2 giữ xuống-lùi).
            Match crouchBlock = CreateTrainingMatch();
            crouchBlock.State.P1 = new FighterState(0, 0, true);
            crouchBlock.State.P2 = new FighterState(600, 0, false);
            FrameInput p2DownBack = new FrameInput(InputButtons.Right | InputButtons.Down);

            crouchBlock.Tick(new FrameInput(InputButtons.Light | InputButtons.Medium), p2DownBack);
            for (int i = 0; i < 4; i++) crouchBlock.Tick(default, p2DownBack);
            Assert.That(crouchBlock.State.P2.Action, Is.EqualTo(FighterAction.Thrown));
        }

        // Test 5
        [Test]
        public void CannotThrowOpponentInHitstunBlockstunKnockedDownOrAirborne_Whiffs()
        {
            FighterAction[] unthrowable =
            {
                FighterAction.Hitstun,
                FighterAction.Blockstun,
                FighterAction.KnockedDown,
                FighterAction.Airborne
            };

            foreach (FighterAction action in unthrowable)
            {
                Match match = CreateTrainingMatch();
                match.State.P1 = new FighterState(0, 0, true);
                FighterState p2 = new FighterState(650, action == FighterAction.Airborne ? 500 : 0, false);
                p2.Action = action;
                p2.ActionTick = 1;
                p2.HitstunDuration = 30;
                p2.BlockstunDuration = 30;
                p2.KnockdownDuration = 50;
                p2.VelY = 0;
                match.State.P2 = p2;

                match.Tick(new FrameInput(InputButtons.Light | InputButtons.Medium), default);
                for (int i = 0; i < 6; i++)
                {
                    match.Tick(default, default);
                    Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.ThrowGrab), Is.False, $"Should not grab {action}");
                }

                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.ThrowAttempt), $"Should whiff against {action}");
            }
        }

        // Test 6
        [Test]
        public void ThrowTech_PressedAtAnimTick5_NoDamage_ThrowTechEvent_Separated1200_BothBusy18Ticks()
        {
            Match match = CreateTrainingMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            FrameInput throwBtn = new FrameInput(InputButtons.Light | InputButtons.Medium);
            match.Tick(throwBtn, default);
            for (int i = 0; i < 4; i++) match.Tick(default, default);
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Thrown));

            // 4 tick đầu hoạt cảnh không bấm gì; tick thứ 5 người 2 bấm gỡ (Nhẹ + Vừa).
            for (int t = 1; t <= 4; t++) match.Tick(default, default);
            match.Tick(default, throwBtn);

            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.ThrowTech), Is.True);
            Assert.That(match.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(Math.Abs(match.State.P2.X - match.State.P1.X), Is.GreaterThanOrEqualTo(1200));
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.ThrowRecovering));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.ThrowRecovering));

            // Cả hai bận đúng 18 tick.
            for (int r = 1; r <= 18; r++)
            {
                match.Tick(default, default);
                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.ThrowRecovering), $"P1 rec tick {r}");
                Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.ThrowRecovering), $"P2 rec tick {r}");
            }

            match.Tick(default, default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Standing));
        }

    }
}
