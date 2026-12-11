using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class ThrowTests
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

        private static Match CreateTrainingMatch()
        {
            MoveSet m = CreateFullMoveSet();
            return new Match(m, m, MatchRules.Training);
        }

        private static Match CreateVersusMatch()
        {
            MoveSet m = CreateFullMoveSet();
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
            Assert.That(HasEvent(match, CombatEventType.ThrowGrab), Is.True);

            // 30 tick hoạt cảnh ném.
            for (int i = 1; i <= 30; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(HasEvent(match, CombatEventType.ThrowLand), Is.True);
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
                Assert.That(HasEvent(whiffMatch, CombatEventType.ThrowGrab), Is.False);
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
                    Assert.That(HasEvent(match, CombatEventType.ThrowGrab), Is.False, $"Should not grab {action}");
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

            Assert.That(HasEvent(match, CombatEventType.ThrowTech), Is.True);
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

        // Test 7
        [Test]
        public void ThrowTechTooLate_PressedAtAnimTick11_FailsAndDeals1200()
        {
            Match match = CreateTrainingMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            FrameInput throwBtn = new FrameInput(InputButtons.Light | InputButtons.Medium);
            match.Tick(throwBtn, default);
            for (int i = 0; i < 4; i++) match.Tick(default, default);
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Thrown));

            // Bấm ở tick thứ 11 (> ThrowTechWindow = 10): không gỡ được.
            for (int t = 1; t <= 30; t++)
            {
                FrameInput p2In = t == 11 ? throwBtn : default;
                match.Tick(default, p2In);
                Assert.That(HasEvent(match, CombatEventType.ThrowTech), Is.False, $"Tick {t}");
            }

            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 1200));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
        }

        // Test 8
        [Test]
        public void MutualThrow_BothPressSameTickInRange_AutoTechsNoDamage()
        {
            Match match = CreateTrainingMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            FrameInput throwBtn = new FrameInput(InputButtons.Light | InputButtons.Medium);
            match.Tick(throwBtn, throwBtn);
            for (int i = 0; i < 4; i++) match.Tick(default, default);

            Assert.That(HasEvent(match, CombatEventType.ThrowTech), Is.True);
            Assert.That(match.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(Math.Abs(match.State.P2.X - match.State.P1.X), Is.GreaterThanOrEqualTo(1200));
        }

        // Test 9
        [Test]
        public void StrikeBeatsThrow_P2LightHitsP1OnThrowTick3_InterruptsThrowNoGrab()
        {
            Match match = CreateTrainingMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            // P2 bấm Nhẹ ở tick 1 (active ở tick 4).
            // P1 bấm Ném ở tick 2 -> tick 4 là tick 3 của động tác ném -> bị Nhẹ đánh trúng.
            match.Tick(default, new FrameInput(InputButtons.Light));
            match.Tick(new FrameInput(InputButtons.Light | InputButtons.Medium), default);
            match.Tick(default, default);
            match.Tick(default, default);

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Hitstun));
            Assert.That(match.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth - 300));
            Assert.That(HasEvent(match, CombatEventType.ThrowGrab), Is.False);
        }

        // Test 10
        [Test]
        public void BackwardThrow_P1HoldsBackAtGrab_SwapsSidesAndP1TurnsToFaceP2()
        {
            Match match = CreateTrainingMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            int oldP1X = match.State.P1.X;
            FrameInput throwBtn = new FrameInput(InputButtons.Light | InputButtons.Medium);
            FrameInput holdBack = new FrameInput(InputButtons.Left);

            match.Tick(throwBtn, default);
            for (int tick = 2; tick <= 4; tick++) match.Tick(holdBack, default);
            match.Tick(holdBack, default); // tick 5: bắt được khi đang giữ lùi!

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Throwing));
            Assert.That(match.State.P1.ThrowBackward, Is.True);

            for (int i = 0; i < 30; i++) match.Tick(default, default);

            // P2 rơi phía sau lưng P1 cũ (-1100), P1 quay mặt sang trái về phía P2.
            Assert.That(match.State.P2.X, Is.EqualTo(oldP1X - 1100));
            Assert.That(match.State.P2.X, Is.LessThan(match.State.P1.X));
            Assert.That(match.State.P1.FacingRight, Is.False);
        }

        // Test 11
        [Test]
        public void CornerThrow_P2AtRightWall_ClampedAt7500WithoutOverlap()
        {
            Match match = CreateTrainingMatch();
            match.State.P1 = new FighterState(6900, 0, true);
            match.State.P2 = new FighterState(7500, 0, false);

            match.Tick(new FrameInput(InputButtons.Light | InputButtons.Medium), default);
            for (int i = 0; i < 4 + 30; i++) match.Tick(default, default);

            Assert.That(match.State.P2.X, Is.EqualTo(MoveConfig.StageMaxX));
            Assert.That(Math.Abs(match.State.P2.X - match.State.P1.X), Is.GreaterThanOrEqualTo(MoveConfig.PushboxWidth));
        }

        // Test 12
        [Test]
        public void ThrowKO_P2At1000Health_EmitsKOAndFollowsKoFlow()
        {
            Match match = CreateVersusMatch();
            for (int i = 0; i < match.Rules.IntroTicks; i++) match.Tick(default, default);

            match.State.P1 = new FighterState(0, 0, true);
            FighterState p2 = new FighterState(700, 0, false);
            p2.Health = 1000;
            match.State.P2 = p2;

            match.Tick(new FrameInput(InputButtons.Light | InputButtons.Medium), default);
            for (int i = 0; i < 4 + 30; i++) match.Tick(default, default);

            Assert.That(match.State.P2.Health, Is.EqualTo(0));
            Assert.That(match.State.IsRoundOver, Is.True);
            Assert.That(match.State.RoundWinner, Is.EqualTo(MatchWinner.Player1));
            Assert.That(match.State.HitstopTicks, Is.EqualTo(CombatConfig.KoHitstop));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KoLaunched));
            Assert.That(HasEvent(match, CombatEventType.KO), Is.True);
        }

        // Test 13
        [Test]
        public void CannotThrowInIntroOrRoundEnd_PressingLightPlusMediumDoesNothing()
        {
            Match match = CreateVersusMatch();
            FrameInput throwBtn = new FrameInput(InputButtons.Light | InputButtons.Medium);

            // Trong Intro: bấm L + M không ra ném.
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Intro));
            match.Tick(throwBtn, throwBtn);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Standing));

            // Đưa sang Fighting rồi TimeOver -> RoundEnd.
            for (int i = 1; i < match.Rules.IntroTicks; i++) match.Tick(default, default);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(650, 0, false);
            match.State.TimerTicks = 1;
            match.Tick(default, default);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.RoundEnd));

            // Trong RoundEnd: bấm L + M không ra ném.
            match.Tick(throwBtn, throwBtn);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Standing));
        }

        // Test 14
        [Test]
        public void Deterministic3000TicksWithThrowsAndTechsVersus_Seed12345_ProducesIdenticalStateAndEvents()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[3000];
            FrameInput[] p2Inputs = new FrameInput[3000];

            for (int i = 0; i < 3000; i++)
            {
                p1Inputs[i] = NextRandomThrowInput(rng);
                p2Inputs[i] = NextRandomThrowInput(rng);
            }

            Match matchA = CreateVersusMatch();
            Match matchB = CreateVersusMatch();

            for (int tick = 0; tick < 3000; tick++)
            {
                matchA.Tick(p1Inputs[tick], p2Inputs[tick]);
                matchB.Tick(p1Inputs[tick], p2Inputs[tick]);

                Assert.That(matchA.Events.Count, Is.EqualTo(matchB.Events.Count), $"Tick {tick + 1} event count");
                for (int e = 0; e < matchA.Events.Count; e++)
                {
                    Assert.That(matchA.Events[e], Is.EqualTo(matchB.Events[e]), $"Tick {tick + 1} event {e}");
                }

                Assert.That(matchA.State.P1.Action, Is.EqualTo(matchB.State.P1.Action), $"Tick {tick + 1} P1 action");
                Assert.That(matchA.State.P2.Action, Is.EqualTo(matchB.State.P2.Action), $"Tick {tick + 1} P2 action");
                Assert.That(matchA.State.P1.X, Is.EqualTo(matchB.State.P1.X), $"Tick {tick + 1} P1 X");
                Assert.That(matchA.State.P2.X, Is.EqualTo(matchB.State.P2.X), $"Tick {tick + 1} P2 X");
            }

            Assert.That(matchA.State.Phase, Is.EqualTo(matchB.State.Phase));
            Assert.That(matchA.State.RoundNumber, Is.EqualTo(matchB.State.RoundNumber));
            Assert.That(matchA.State.P1RoundWins, Is.EqualTo(matchB.State.P1RoundWins));
            Assert.That(matchA.State.P2RoundWins, Is.EqualTo(matchB.State.P2RoundWins));
            Assert.That(matchA.State.P1.Health, Is.EqualTo(matchB.State.P1.Health));
            Assert.That(matchA.State.P2.Health, Is.EqualTo(matchB.State.P2.Health));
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
    }
}
