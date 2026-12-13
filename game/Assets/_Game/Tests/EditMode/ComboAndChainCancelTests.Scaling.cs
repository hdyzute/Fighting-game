using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class ComboAndChainCancelTests
    {

        // Test 7
        [Test]
        public void NoDownwardOrHeavyOrAirCancel_AllRejected()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();

            // 1. Vừa trúng -> bấm Nhẹ trong cửa sổ: không hủy.
            Match medMatch = CreateTrainingMatch(moves);
            medMatch.State.P1 = new FighterState(0, 0, true);
            medMatch.State.P2 = new FighterState(600, 0, false);
            medMatch.Tick(new FrameInput(InputButtons.Medium), default);
            for (int i = 0; i < 6; i++) medMatch.Tick(default, default); // trúng ở tick 7
            for (int h = 1; h <= 9; h++)
            {
                medMatch.Tick(h == 2 ? new FrameInput(InputButtons.Light) : default, default);
            }
            medMatch.Tick(default, default);
            Assert.That(medMatch.State.P1.CurrentMove, Is.SameAs(moves.Medium));

            // 2. Mạnh trúng -> bấm bất kỳ phím nào: không hủy.
            Match heavyMatch = CreateTrainingMatch(moves);
            heavyMatch.State.P1 = new FighterState(0, 0, true);
            heavyMatch.State.P2 = new FighterState(600, 0, false);
            heavyMatch.Tick(new FrameInput(InputButtons.Heavy), default);
            for (int i = 0; i < 10; i++) heavyMatch.Tick(default, default); // trúng ở tick 11
            for (int h = 1; h <= 11; h++)
            {
                heavyMatch.Tick(h == 2 ? new FrameInput(InputButtons.Light | InputButtons.Medium | InputButtons.Heavy) : default, default);
            }
            heavyMatch.Tick(default, default);
            Assert.That(heavyMatch.State.P1.CurrentMove, Is.SameAs(moves.Heavy));

            // 3. Không Nhẹ trúng trên không -> bấm Vừa: không hủy.
            Match airMatch = CreateTrainingMatch(moves);
            FighterState p1Air = new FighterState(0, 600, true);
            p1Air.Action = FighterAction.Attacking;
            p1Air.ActionTick = moves.AirLight.ActiveStartTick - 1;
            p1Air.CurrentMove = moves.AirLight;
            p1Air.CurrentMoveStrength = AttackStrength.Light;
            p1Air.CurrentAttackStance = AttackStance.Airborne;
            p1Air.HasUsedAirAttack = true;
            p1Air.VelY = 0;
            airMatch.State.P1 = p1Air;
            airMatch.State.P2 = new FighterState(500, 0, false);

            airMatch.Tick(default, default); // trúng
            Assert.That(airMatch.State.HitstopTicks, Is.EqualTo(7));
            for (int h = 1; h <= 7; h++)
            {
                airMatch.Tick(h == 2 ? new FrameInput(InputButtons.Medium) : default, default);
            }
            airMatch.Tick(default, default);
            Assert.That(airMatch.State.P1.CurrentMove, Is.SameAs(moves.AirLight));
        }

        // Test 8
        [Test]
        public void Blockstring_LightBlockedCancelsIntoMedium_HitsDuringBlockstun_BlockedZeroDamageZeroCombo()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);

            // P2 giữ xuống-lùi (hoặc lùi ở tick chạm) để không đi lùi ra khỏi tầm trước khi đòn Nhẹ chạm.
            FrameInput p2Guard = new FrameInput(InputButtons.Right | InputButtons.Down);
            match.Tick(new FrameInput(InputButtons.Light), p2Guard);
            for (int i = 0; i < 3; i++) match.Tick(default, p2Guard);

            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(0));
            Assert.That(match.State.HitstopTicks, Is.EqualTo(5));

            // BlockHitstop 5 tick: bấm Vừa ở tick 2; P2 buông phím (auto-block trong Blockstun).
            for (int h = 1; h <= 5; h++)
            {
                match.Tick(h == 2 ? new FrameInput(InputButtons.Medium) : default, default);
            }

            // Vừa bắt đầu sau hitstop, active ở tick 7 (lúc P2 vẫn còn trong Blockstun 10 tick).
            bool sawSecondBlock = false;
            for (int i = 1; i <= 7; i++)
            {
                match.Tick(default, default);
                if (TestMatchHelpers.HasEvent(match, CombatEventType.Blocked))
                {
                    sawSecondBlock = true;
                }
            }

            Assert.That(sawSecondBlock, Is.True);
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(0));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(0));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
        }

        // Test 9
        [Test]
        public void ComboScaling_ScaleDamageMatchesFormulaAndMinimum1()
        {
            int[] expected = { 1000, 1000, 800, 700, 600, 500, 400, 300, 300 };
            for (int n = 1; n <= 9; n++)
            {
                Assert.That(ComboScaling.ScaleDamage(1000, n), Is.EqualTo(expected[n - 1]), $"Hit {n}");
            }

            Assert.That(ComboScaling.ScaleDamage(1, 9), Is.EqualTo(1));
        }

        // Test 10
        [Test]
        public void NewComboAfterRecovery_ResetsComboCountTo1AndDealsFull300()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);

            // Đòn Nhẹ 1 trúng.
            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(default, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(1));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 300));

            // Đợi P2 hết hitstop + hitstun về Standing.
            for (int i = 0; i < 30; i++) match.Tick(default, default);
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Standing));

            // Đưa P1 áp sát lại và đánh Nhẹ lần 2.
            match.State.P1 = new FighterState(match.State.P2.X - 600, 0, true);
            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(default, default);

            Assert.That(match.State.P2.ComboCount, Is.EqualTo(1));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(300));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 600));
        }

        // Test 11
        [Test]
        public void JumpInLink_DeepAirHeavyAtYAtMost400_LandsIntoCrouchMedium_2HitCombo1400Damage()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);

            // P1 nhảy sâu xuống Y = 300 (<= 400), VelY = -120, tick kế tiếp Không Mạnh active và trúng P2.
            FighterState p1 = new FighterState(0, 300, true);
            p1.Action = FighterAction.Attacking;
            p1.ActionTick = moves.AirHeavy.ActiveStartTick - 1;
            p1.CurrentMove = moves.AirHeavy;
            p1.CurrentMoveStrength = AttackStrength.Heavy;
            p1.CurrentAttackStance = AttackStance.Airborne;
            p1.HasUsedAirAttack = true;
            p1.VelX = 0;
            p1.VelY = -120;
            match.State.P1 = p1;
            match.State.P2 = new FighterState(600, 0, false);

            // Trúng Không Mạnh (850 dmg, 11 hitstop, 21 hitstun).
            match.Tick(default, default);
            Assert.That(match.State.P1.Y, Is.LessThanOrEqualTo(400));
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(1));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(850));

            // Chạy hết hitstop, rơi chạm đất, qua Landing 3 tick -> bấm Xuống + Vừa sớm nhất có thể.
            bool pressedCrouchMedium = false;
            for (int i = 0; i < 40; i++)
            {
                bool aboutToAct = match.State.HitstopTicks == 0 &&
                                  match.State.P1.Action == FighterAction.Landing &&
                                  match.State.P1.ActionTick == MoveConfig.LandingTicks;
                FrameInput p1Input = !pressedCrouchMedium && aboutToAct
                    ? new FrameInput(InputButtons.Down | InputButtons.Medium)
                    : pressedCrouchMedium
                        ? new FrameInput(InputButtons.Down)
                        : default;
                if (aboutToAct) pressedCrouchMedium = true;

                match.Tick(p1Input, default);

                if (match.State.P2.ComboCount == 2)
                {
                    break;
                }
            }

            Assert.That(pressedCrouchMedium, Is.True);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(2));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(1400));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 1400));
        }

        // Test 12
        [Test]
        public void ComboKO_OpponentAt1000Health_LightMediumHeavyKOsOnThirdHit()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            FighterState p2 = new FighterState(600, 0, false);
            p2.Health = 1000;
            match.State.P2 = p2;

            // Đòn 1: Nhẹ (-300 -> 700).
            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(default, default);
            Assert.That(match.State.P2.Health, Is.EqualTo(700));
            Assert.That(match.State.IsRoundOver, Is.False);

            // Hủy sang Vừa (-600 -> 100).
            for (int h = 1; h <= 7; h++) match.Tick(h == 2 ? new FrameInput(InputButtons.Medium) : default, default);
            for (int i = 1; i <= 7; i++) match.Tick(default, default);
            Assert.That(match.State.P2.Health, Is.EqualTo(100));
            Assert.That(match.State.IsRoundOver, Is.False);

            // Hủy sang Mạnh (-720 -> 0 -> K.O. ở đòn thứ 3).
            for (int h = 1; h <= 9; h++) match.Tick(h == 2 ? new FrameInput(InputButtons.Heavy) : default, default);
            for (int i = 1; i <= 11; i++) match.Tick(default, default);

            Assert.That(match.State.P2.Health, Is.EqualTo(0));
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(3));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(1620));
            Assert.That(match.State.IsRoundOver, Is.True);
            Assert.That(match.State.RoundWinner, Is.EqualTo(MatchWinner.Player1));
            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.KO), Is.True);
        }

        // Test 13
        [Test]
        public void Deterministic3000TicksWithChainCancelsVersus_Seed12345_ProducesIdenticalStateAndEventsEveryTick()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[3000];
            FrameInput[] p2Inputs = new FrameInput[3000];

            for (int i = 0; i < 3000; i++)
            {
                p1Inputs[i] = NextRandomComboInput(rng);
                p2Inputs[i] = NextRandomComboInput(rng);
            }

            MoveSet moves = TestMatchHelpers.CreateNineMoveSet();
            Match matchA = new Match(moves, moves, MatchRules.Versus);
            Match matchB = new Match(moves, moves, MatchRules.Versus);

            for (int tick = 0; tick < 3000; tick++)
            {
                matchA.Tick(p1Inputs[tick], p2Inputs[tick]);
                matchB.Tick(p1Inputs[tick], p2Inputs[tick]);

                Assert.That(matchA.Events.Count, Is.EqualTo(matchB.Events.Count), $"Tick {tick + 1} event count");
                for (int e = 0; e < matchA.Events.Count; e++)
                {
                    Assert.That(matchA.Events[e], Is.EqualTo(matchB.Events[e]), $"Tick {tick + 1} event {e}");
                }

                Assert.That(matchA.State.P1.ComboCount, Is.EqualTo(matchB.State.P1.ComboCount), $"Tick {tick + 1} P1 combo");
                Assert.That(matchA.State.P2.ComboCount, Is.EqualTo(matchB.State.P2.ComboCount), $"Tick {tick + 1} P2 combo");
                Assert.That(matchA.State.P1.ComboDamage, Is.EqualTo(matchB.State.P1.ComboDamage), $"Tick {tick + 1} P1 dmg");
                Assert.That(matchA.State.P2.ComboDamage, Is.EqualTo(matchB.State.P2.ComboDamage), $"Tick {tick + 1} P2 dmg");
            }

            Assert.That(matchA.State.Phase, Is.EqualTo(matchB.State.Phase));
            Assert.That(matchA.State.RoundNumber, Is.EqualTo(matchB.State.RoundNumber));
            Assert.That(matchA.State.P1RoundWins, Is.EqualTo(matchB.State.P1RoundWins));
            Assert.That(matchA.State.P2RoundWins, Is.EqualTo(matchB.State.P2RoundWins));
            Assert.That(matchA.State.TimerTicks, Is.EqualTo(matchB.State.TimerTicks));
            Assert.That(matchA.State.P1.Health, Is.EqualTo(matchB.State.P1.Health));
            Assert.That(matchA.State.P2.Health, Is.EqualTo(matchB.State.P2.Health));
        }

    }
}
