using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class MeterTests
    {

        // Test 9
        [Test]
        public void FullCombo_At600_LightMediumHeavyRush_All4Hit_ComboCount4_Damage2180_Knockdown()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            Match match = TestMatchHelpers.CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);

            // 1. Nhẹ (300).
            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(default, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(1));

            // 2. Hủy -> Vừa (600).
            for (int h = 1; h <= 7; h++) match.Tick(h == 2 ? new FrameInput(InputButtons.Medium) : default, default);
            for (int i = 1; i <= 7; i++) match.Tick(default, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(2));

            // 3. Hủy -> Mạnh (720).
            for (int h = 1; h <= 9; h++) match.Tick(h == 2 ? new FrameInput(InputButtons.Heavy) : default, default);
            for (int i = 1; i <= 11; i++) match.Tick(default, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(3));

            // 4. Hủy -> Lao tới (tiến + U, 800 * 70% = 560, ngã).
            FrameInput holdForward = new FrameInput(InputButtons.Right);
            for (int h = 1; h <= 11; h++)
            {
                match.Tick(h == 2 ? new FrameInput(InputButtons.Right | InputButtons.Special) : holdForward, default);
            }

            match.Tick(holdForward, default);
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.Rush));

            for (int i = 2; i <= 14; i++) match.Tick(default, default);

            Assert.That(match.State.P2.ComboCount, Is.EqualTo(4));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(2180));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 2180));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
        }

        // Test 10
        [Test]
        public void NonCancelableMoves_WhiffLight_CrouchHeavy_AirMedium_Rush_AllRejectSpecialCancel()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();

            // 1. Nhẹ trượt rồi U -> không hủy.
            Match whiff = TestMatchHelpers.CreateTrainingMatch(moves);
            whiff.State.P1 = new FighterState(0, 0, true);
            whiff.State.P2 = new FighterState(3000, 0, false);
            whiff.Tick(new FrameInput(InputButtons.Light), default);
            for (int tick = 2; tick <= 13; tick++)
            {
                whiff.Tick(tick == 7 ? new FrameInput(InputButtons.Special) : default, default);
                Assert.That(whiff.State.P1.CurrentMove, Is.SameAs(moves.Light));
            }

            // 2. Ngồi Mạnh trúng rồi U -> không hủy.
            Match sweep = TestMatchHelpers.CreateTrainingMatch(moves);
            sweep.State.P1 = new FighterState(0, 0, true);
            sweep.State.P2 = new FighterState(600, 0, false);
            sweep.Tick(new FrameInput(InputButtons.Down | InputButtons.Heavy), default);
            for (int i = 0; i < 9; i++) sweep.Tick(new FrameInput(InputButtons.Down), default);
            for (int h = 1; h <= 11; h++) sweep.Tick(h == 2 ? new FrameInput(InputButtons.Special) : default, default);
            sweep.Tick(default, default);
            Assert.That(sweep.State.P1.CurrentMove, Is.SameAs(moves.CrouchHeavy));

            // 3. Không Vừa trúng rồi U -> không hủy.
            Match air = TestMatchHelpers.CreateTrainingMatch(moves);
            FighterState p1Air = new FighterState(0, 600, true);
            p1Air.Action = FighterAction.Attacking;
            p1Air.ActionTick = moves.AirMedium.ActiveStartTick - 1;
            p1Air.CurrentMove = moves.AirMedium;
            p1Air.CurrentMoveStrength = AttackStrength.Medium;
            p1Air.CurrentAttackStance = AttackStance.Airborne;
            p1Air.CurrentMoveKind = MoveKind.Normal;
            p1Air.HasUsedAirAttack = true;
            p1Air.VelY = 0;
            air.State.P1 = p1Air;
            air.State.P2 = new FighterState(500, 0, false);
            air.Tick(default, default);
            for (int h = 1; h <= 9; h++) air.Tick(h == 2 ? new FrameInput(InputButtons.Special) : default, default);
            air.Tick(default, default);
            Assert.That(air.State.P1.CurrentMove, Is.SameAs(moves.AirMedium));

            // 4. Lao tới trúng rồi U -> không hủy sang đặc biệt khác.
            Match rush = TestMatchHelpers.CreateTrainingMatch(moves);
            rush.State.P1 = new FighterState(0, 0, true);
            rush.State.P2 = new FighterState(1800, 0, false);
            rush.Tick(new FrameInput(InputButtons.Right | InputButtons.Special), default);
            for (int i = 0; i < 13; i++) rush.Tick(default, default);
            Assert.That(rush.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
            for (int h = 1; h <= 11; h++) rush.Tick(h == 2 ? new FrameInput(InputButtons.Special) : default, default);
            rush.Tick(default, default);
            Assert.That(rush.State.P1.CurrentMove, Is.SameAs(moves.Rush));
        }

        // Test 11
        [Test]
        public void Meter_NormalHit50And25_Block25And12_CapsAt1000_PersistsToRound2_ResetsOnRematch()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();

            // 1. Nhẹ trúng: +50 / +25.
            Match hitMatch = TestMatchHelpers.CreateTrainingMatch(moves);
            hitMatch.State.P1 = new FighterState(0, 0, true);
            hitMatch.State.P2 = new FighterState(600, 0, false);
            hitMatch.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) hitMatch.Tick(default, default);
            Assert.That(hitMatch.State.P1.Meter, Is.EqualTo(50));
            Assert.That(hitMatch.State.P2.Meter, Is.EqualTo(25));

            // 2. Nhẹ bị đỡ: +25 / +12.
            Match blockMatch = TestMatchHelpers.CreateTrainingMatch(moves);
            blockMatch.State.P1 = new FighterState(0, 0, true);
            blockMatch.State.P2 = new FighterState(600, 0, false);
            FrameInput guard = new FrameInput(InputButtons.Right | InputButtons.Down);
            blockMatch.Tick(new FrameInput(InputButtons.Light), guard);
            for (int i = 0; i < 3; i++) blockMatch.Tick(default, guard);
            Assert.That(blockMatch.State.P1.Meter, Is.EqualTo(25));
            Assert.That(blockMatch.State.P2.Meter, Is.EqualTo(12));

            // 3. Không vượt 1000.
            FighterState nearCap = hitMatch.State.P1;
            nearCap.Meter = 980;
            MeterSystem.AddMeter(ref nearCap, 50);
            Assert.That(nearCap.Meter, Is.EqualTo(1000));

            // 4. Giữ sang hiệp 2, về 0 khi đấu lại (rematch).
            Match versus = TestMatchHelpers.CreateVersusMatch(moves);
            TestMatchHelpers.AdvanceThroughIntro(versus);
            FighterState vp1 = versus.State.P1;
            FighterState vp2 = versus.State.P2;
            vp1.Meter = 450;
            vp2.Meter = 300;
            vp2.Health = 5000;
            versus.State.P1 = vp1;
            versus.State.P2 = vp2;

            // Kết thúc hiệp 1 (P1 thắng).
            versus.State.TimerTicks = 1;
            versus.Tick(default, default);
            for (int i = 0; i < 120; i++) versus.Tick(default, default);

            Assert.That(versus.State.RoundNumber, Is.EqualTo(2));
            Assert.That(versus.State.P1.Meter, Is.EqualTo(450));
            Assert.That(versus.State.P2.Meter, Is.EqualTo(300));

            // Kết thúc hiệp 2 -> MatchEnd -> Rematch -> nộ về 0.
            TestMatchHelpers.AdvanceThroughIntro(versus);
            vp2 = versus.State.P2;
            vp2.Health = 4000;
            versus.State.P2 = vp2;
            versus.State.TimerTicks = 1;
            versus.Tick(default, default);
            for (int i = 0; i < 120; i++) versus.Tick(default, default);
            Assert.That(versus.State.Phase, Is.EqualTo(MatchPhase.MatchEnd));

            for (int i = 0; i < 65; i++) versus.Tick(default, default);
            versus.Tick(new FrameInput(InputButtons.Light), default);
            Assert.That(versus.State.Phase, Is.EqualTo(MatchPhase.Intro));
            Assert.That(versus.State.RoundNumber, Is.EqualTo(1));
            Assert.That(versus.State.P1.Meter, Is.EqualTo(0));
            Assert.That(versus.State.P2.Meter, Is.EqualTo(0));
        }

        // Test 15
        [Test]
        public void TrainingRegen_RestoresHealthAndFillsMeterTo1000Together()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            Match match = TestMatchHelpers.CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);

            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(default, default);
            Assert.That(match.State.P2.Health, Is.EqualTo(9700));
            Assert.That(match.State.P1.Meter, Is.EqualTo(50));

            for (int i = 0; i < 40 && !(match.State.HitstopTicks == 0 && match.State.P1.Action == FighterAction.Standing && match.State.P2.Action == FighterAction.Standing); i++)
            {
                match.Tick(default, default);
            }

            for (int t = 1; t <= 59; t++) match.Tick(default, default);
            Assert.That(match.State.P2.Health, Is.EqualTo(9700));
            Assert.That(match.State.P1.Meter, Is.LessThan(1000));

            match.Tick(default, default);
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P1.Meter, Is.EqualTo(CombatConfig.MaxMeter));
            Assert.That(match.State.P2.Meter, Is.EqualTo(CombatConfig.MaxMeter));
        }

        // Test 16
        [Test]
        public void Deterministic3000TicksVersusWithSpecialsAndSupers_Seed12345_IdenticalStateAndEvents()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[3000];
            FrameInput[] p2Inputs = new FrameInput[3000];
            for (int i = 0; i < 3000; i++)
            {
                p1Inputs[i] = NextRandomFullInput(rng);
                p2Inputs[i] = NextRandomFullInput(rng);
            }

            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            Match matchA = TestMatchHelpers.CreateVersusMatch(moves);
            Match matchB = TestMatchHelpers.CreateVersusMatch(moves);

            // Nộ ban đầu đầy để cả hai dễ kích hoạt Tuyệt kỹ.
            TestMatchHelpers.SetFullMeter(matchA);
            TestMatchHelpers.SetFullMeter(matchB);

            for (int tick = 0; tick < 3000; tick++)
            {
                matchA.Tick(p1Inputs[tick], p2Inputs[tick]);
                matchB.Tick(p1Inputs[tick], p2Inputs[tick]);

                Assert.That(matchA.Events.Count, Is.EqualTo(matchB.Events.Count), $"Tick {tick + 1} event count");
                for (int e = 0; e < matchA.Events.Count; e++)
                {
                    Assert.That(matchA.Events[e], Is.EqualTo(matchB.Events[e]), $"Tick {tick + 1} event {e}");
                }

                Assert.That(matchA.State.SuperFreezeTicks, Is.EqualTo(matchB.State.SuperFreezeTicks), $"Tick {tick + 1} freeze");
                Assert.That(matchA.State.P1.Meter, Is.EqualTo(matchB.State.P1.Meter), $"Tick {tick + 1} P1 meter");
                Assert.That(matchA.State.P2.Meter, Is.EqualTo(matchB.State.P2.Meter), $"Tick {tick + 1} P2 meter");
                TestMatchHelpers.AssertProjectilesEqual(matchA.State.P1Projectile, matchB.State.P1Projectile, $"Tick {tick + 1} P1Proj");
                TestMatchHelpers.AssertProjectilesEqual(matchA.State.P2Projectile, matchB.State.P2Projectile, $"Tick {tick + 1} P2Proj");
            }

            Assert.That(matchA.State.Tick, Is.EqualTo(matchB.State.Tick));
            Assert.That(matchA.State.Phase, Is.EqualTo(matchB.State.Phase));
            Assert.That(matchA.State.TimerTicks, Is.EqualTo(matchB.State.TimerTicks));
            Assert.That(matchA.State.P1RoundWins, Is.EqualTo(matchB.State.P1RoundWins));
            Assert.That(matchA.State.P2RoundWins, Is.EqualTo(matchB.State.P2RoundWins));
            Assert.That(matchA.State.P1.X, Is.EqualTo(matchB.State.P1.X));
            Assert.That(matchA.State.P2.X, Is.EqualTo(matchB.State.P2.X));
            Assert.That(matchA.State.P1.Health, Is.EqualTo(matchB.State.P1.Health));
            Assert.That(matchA.State.P2.Health, Is.EqualTo(matchB.State.P2.Health));
        }

        private static FrameInput NextRandomFullInput(Random rng)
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
            else if (atk == 4 || atk == 5) buttons |= InputButtons.Special;
            else if (atk == 6) buttons |= InputButtons.Super;
            else if (atk == 7) buttons |= InputButtons.Light | InputButtons.Medium;

            return new FrameInput(buttons);
        }

    }
}
