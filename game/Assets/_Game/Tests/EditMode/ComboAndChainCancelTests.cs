using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class ComboAndChainCancelTests
    {
        private static MoveSet CreateComboMoveSet()
        {
            // Nhẹ, Vừa đứng dùng Pushback mới (250, 350); các số khác theo bảng chuẩn.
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

        private static Match CreateTrainingMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? CreateComboMoveSet();
            return new Match(m, m, MatchRules.Training);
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
        public void StandingCombo_LightMediumHeavyAt600_All3HitWithScaling300_600_720_Total1620()
        {
            MoveSet moves = CreateComboMoveSet();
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
            MoveSet moves = CreateComboMoveSet();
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
            MoveSet moves = CreateComboMoveSet();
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
            MoveSet moves = CreateComboMoveSet();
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
            Assert.That(HasEvent(match, CombatEventType.AttackStarted), Is.True);
        }

        // Test 5
        [Test]
        public void ExpiredCancelWindow_MediumPressedOnTick9AfterHitstop_DoesNotCancelLight()
        {
            MoveSet moves = CreateComboMoveSet();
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
            Assert.That(HasEvent(match, CombatEventType.AttackStarted), Is.False);
        }

        // Test 6
        [Test]
        public void WhiffedLight_MediumPressedDuringRecovery_DoesNotCancel()
        {
            MoveSet moves = CreateComboMoveSet();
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

        // Test 7
        [Test]
        public void NoDownwardOrHeavyOrAirCancel_AllRejected()
        {
            MoveSet moves = CreateComboMoveSet();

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
            MoveSet moves = CreateComboMoveSet();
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
                if (HasEvent(match, CombatEventType.Blocked))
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
            MoveSet moves = CreateComboMoveSet();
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
            MoveSet moves = CreateComboMoveSet();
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
            MoveSet moves = CreateComboMoveSet();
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
            Assert.That(HasEvent(match, CombatEventType.KO), Is.True);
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

            MoveSet moves = CreateComboMoveSet();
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
    }
}
