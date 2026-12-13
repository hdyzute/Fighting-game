using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class ThrowTests
    {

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
                Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.ThrowTech), Is.False, $"Tick {t}");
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

            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.ThrowTech), Is.True);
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
            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.ThrowGrab), Is.False);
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
            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.KO), Is.True);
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

    }
}
