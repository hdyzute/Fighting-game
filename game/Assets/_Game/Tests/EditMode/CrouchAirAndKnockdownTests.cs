using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class CrouchAirAndKnockdownTests
    {
        private static MoveSet CreateNineMoveSet()
        {
            MoveData light = new MoveData(
                startup: 4, active: 3, recovery: 7,
                damage: 300, hitstun: 13, hitstop: 7, pushback: 400,
                hitbox: new Box(350, 1000, 500, 300),
                hitLevel: HitLevel.Mid, blockstun: 10, blockHitstop: 5, blockPushback: 500);

            MoveData medium = new MoveData(
                startup: 7, active: 3, recovery: 14,
                damage: 600, hitstun: 21, hitstop: 9, pushback: 600,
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

        private static MoveSet CreateStandingOnlyMoveSet()
        {
            MoveSet full = CreateNineMoveSet();
            return new MoveSet(full.Light, full.Medium, full.Heavy);
        }

        private static Match CreateTrainingMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? CreateNineMoveSet();
            return new Match(m, m, MatchRules.Training);
        }

        private static Match CreateVersusMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? CreateNineMoveSet();
            return new Match(m, m, MatchRules.Versus);
        }

        private static void AdvanceThroughIntro(Match match)
        {
            for (int i = 0; i < match.Rules.IntroTicks; i++)
            {
                match.Tick(default, default);
            }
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
        public void CrouchLight_StartsImmediatelyFromStandingWithDownOrDownForward_HurtboxHeight1100Throughout()
        {
            MoveSet moves = CreateNineMoveSet();

            // Giữ xuống + Nhẹ cùng tick từ Standing.
            Match matchDown = CreateTrainingMatch(moves);
            matchDown.Tick(new FrameInput(InputButtons.Down | InputButtons.Light), default);

            Assert.That(matchDown.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(matchDown.State.P1.ActionTick, Is.EqualTo(1));
            Assert.That(matchDown.State.P1.CurrentMove, Is.SameAs(moves.CrouchLight));
            Assert.That(matchDown.State.P1.CurrentAttackStance, Is.EqualTo(AttackStance.Crouching));

            // Suốt đòn (tổng 13 tick), hurtbox luôn cao 1100.
            for (int tick = 1; tick <= moves.CrouchLight.TotalTicks; tick++)
            {
                if (tick > 1)
                {
                    matchDown.Tick(new FrameInput(InputButtons.Down), default);
                }

                Assert.That(matchDown.State.P1.Action, Is.EqualTo(FighterAction.Attacking), $"Tick {tick}");
                Box? hurtbox = HitResolver.GetHurtbox(matchDown.State.P1);
                Assert.That(hurtbox.HasValue, Is.True, $"Tick {tick}");
                Assert.That(hurtbox.Value.Height, Is.EqualTo(CombatConfig.CrouchingHurtboxHeight), $"Tick {tick}");
            }

            // Hết đòn vẫn giữ xuống -> về Crouching.
            matchDown.Tick(new FrameInput(InputButtons.Down), default);
            Assert.That(matchDown.State.P1.Action, Is.EqualTo(FighterAction.Crouching));

            // Giữ xuống-tiến + Nhẹ cùng tick từ Standing -> cũng ra Ngồi Nhẹ ngay.
            Match matchDownForward = CreateTrainingMatch(moves);
            matchDownForward.Tick(new FrameInput(InputButtons.Down | InputButtons.Right | InputButtons.Light), default);
            Assert.That(matchDownForward.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(matchDownForward.State.P1.CurrentMove, Is.SameAs(moves.CrouchLight));
            Assert.That(matchDownForward.State.P1.ActionTick, Is.EqualTo(1));
        }

        // Test 2
        [Test]
        public void NullCrouchSlot_ThreeMoveSet_DownPlusLightDoesNotAttack()
        {
            Match match = CreateTrainingMatch(CreateStandingOnlyMoveSet());
            match.Tick(new FrameInput(InputButtons.Down | InputButtons.Light), default);

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Crouching));
            Assert.That(match.State.P1.CurrentMove, Is.Null);
        }

        // Test 3
        [Test]
        public void CrouchAttackIsLow_StandingBackGetsHit_CrouchingBackBlocks()
        {
            // Giữ lùi đứng -> bị trúng.
            Match hitMatch = CreateTrainingMatch();
            hitMatch.State.P1 = new FighterState(0, 0, true);
            hitMatch.State.P2 = new FighterState(700, 0, false);

            FrameInput p2StandBack = new FrameInput(InputButtons.Right);
            hitMatch.Tick(new FrameInput(InputButtons.Down | InputButtons.Light), p2StandBack);
            for (int i = 0; i < 3; i++)
            {
                hitMatch.Tick(new FrameInput(InputButtons.Down), p2StandBack);
            }

            Assert.That(hitMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 250));
            Assert.That(hitMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));

            // Giữ xuống-lùi -> đỡ được.
            Match blockMatch = CreateTrainingMatch();
            blockMatch.State.P1 = new FighterState(0, 0, true);
            blockMatch.State.P2 = new FighterState(700, 0, false);

            FrameInput p2CrouchBack = new FrameInput(InputButtons.Right | InputButtons.Down);
            blockMatch.Tick(new FrameInput(InputButtons.Down | InputButtons.Light), p2CrouchBack);
            for (int i = 0; i < 3; i++)
            {
                blockMatch.Tick(new FrameInput(InputButtons.Down), p2CrouchBack);
            }

            Assert.That(blockMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(blockMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(blockMatch.State.P2.IsCrouchBlocking, Is.True);
        }

        // Test 4
        [Test]
        public void CrouchFrameAdvantage_OnBlockAndOnHitMatchSpecTable()
        {
            Assert.That(MeasureCrouchAdvantage(InputButtons.Light, onBlock: true), Is.EqualTo(1));
            Assert.That(MeasureCrouchAdvantage(InputButtons.Medium, onBlock: true), Is.EqualTo(-3));
            Assert.That(MeasureCrouchAdvantage(InputButtons.Heavy, onBlock: true), Is.EqualTo(-8));

            Assert.That(MeasureCrouchAdvantage(InputButtons.Light, onBlock: false), Is.EqualTo(4));
            Assert.That(MeasureCrouchAdvantage(InputButtons.Medium, onBlock: false), Is.EqualTo(3));
        }

        // Test 5
        [Test]
        public void SweepKnockdown_Deals900_InvulnerableWhileDown_WakesUp50TicksAfterHitstopFacingOpponentAndCanBlock()
        {
            MoveSet moves = CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            // P1 ra Ngồi Mạnh (startup 10 -> trúng ở tick 10).
            match.Tick(new FrameInput(InputButtons.Down | InputButtons.Heavy), default);
            for (int tick = 2; tick <= 10; tick++)
            {
                match.Tick(new FrameInput(InputButtons.Down), default);
            }

            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 900));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
            Assert.That(match.State.HitstopTicks, Is.EqualTo(11));
            Assert.That(HitResolver.GetHurtbox(match.State.P2), Is.Null);

            // 11 tick hitstop.
            for (int i = 0; i < 11; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.HitstopTicks, Is.EqualTo(0));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
            Assert.That(match.State.P2.ActionTick, Is.EqualTo(0));

            // Đưa P1 vòng sang phía bên phải của P2 để kiểm tra lúc P2 đứng dậy phải quay mặt sang phải,
            // đồng thời kiểm tra đòn Nhẹ chồng lên lúc nằm KHÔNG trúng được.
            for (int kdTick = 1; kdTick <= 50; kdTick++)
            {
                if (kdTick == 35)
                {
                    // Đặt P1 ở bên phải P2 (X = P2.X + 700, quay trái), bấm Ngồi Nhẹ (hitbox đè lên chỗ nằm).
                    FighterState p1Moved = new FighterState(match.State.P2.X + 700, 0, false);
                    match.State.P1 = p1Moved;
                    match.Tick(new FrameInput(InputButtons.Down | InputButtons.Light), default);
                }
                else if (kdTick == 48)
                {
                    // Đặt P1 bấm Light ở tick 48 (active ở tick 51 = đúng tick P2 đứng dậy!).
                    match.Tick(new FrameInput(InputButtons.Light), default);
                }
                else
                {
                    match.Tick(default, default);
                }

                Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown), $"KD tick {kdTick}");
                Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 900), $"No damage while knocked down at tick {kdTick}");
            }

            // Tick 51 sau hitstop (đứng dậy đúng sau 50 tick nằm):
            // P1 đang ở bên phải P2 -> P2 quay mặt sang phải, giữ trái (lùi ra xa P1) -> đỡ được ngay tick đứng dậy!
            match.Tick(default, new FrameInput(InputButtons.Left));
            Assert.That(match.State.P2.FacingRight, Is.True);
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 900));
            Assert.That(HasEvent(match, CombatEventType.Blocked), Is.True);
        }

        // Test 6
        [Test]
        public void AirAttack_StartsAirLight_CannotExecuteSecondAirAttackInSameJump()
        {
            MoveSet moves = CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);

            // Nhảy (JumpSquat 4 tick -> tick 5 là Airborne).
            match.Tick(new FrameInput(InputButtons.Up), default);
            for (int i = 0; i < 4; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Airborne));

            // Bấm Nhẹ trên không -> ra Không Nhẹ (tổng 4-1+6+8 = 17 tick).
            match.Tick(new FrameInput(InputButtons.Light), default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.AirLight));
            Assert.That(match.State.P1.CurrentAttackStance, Is.EqualTo(AttackStance.Airborne));
            Assert.That(match.State.P1.HasUsedAirAttack, Is.True);

            // Chạy hết đòn Không Nhẹ khi vẫn còn trên không.
            for (int i = 0; i < moves.AirLight.TotalTicks; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Airborne));
            Assert.That(match.State.P1.Y, Is.GreaterThan(0));

            // Bấm Nhẹ lần nữa trong cùng cú nhảy -> không ra đòn.
            match.Tick(new FrameInput(InputButtons.Light), default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Airborne));
            Assert.That(match.State.P1.CurrentMove, Is.Null);
        }

        // Test 7
        [Test]
        public void NeutralJumpWithAirHeavyAtAirTick5_LandsOnExactSameTickAsEmptyJumpWithUnchangedX()
        {
            Match emptyJump = CreateTrainingMatch();
            Match attackJump = CreateTrainingMatch();

            int startX = attackJump.State.P1.X;

            emptyJump.Tick(new FrameInput(InputButtons.Up), default);
            attackJump.Tick(new FrameInput(InputButtons.Up), default);

            int emptyLandTick = -1;
            int attackLandTick = -1;

            // JumpSquat = tick 1..4; tick 5 là Airborne tick 1 -> tick 9 là Airborne tick 5.
            for (int tick = 2; tick <= 60; tick++)
            {
                FrameInput atkInput = tick == 9 ? new FrameInput(InputButtons.Heavy) : default;
                emptyJump.Tick(default, default);
                attackJump.Tick(atkInput, default);

                if (emptyLandTick < 0 && emptyJump.State.P1.Action == FighterAction.Landing)
                {
                    emptyLandTick = tick;
                }

                if (attackLandTick < 0 && attackJump.State.P1.Action == FighterAction.Landing)
                {
                    attackLandTick = tick;
                }
            }

            // 4 tick JumpSquat + 41 tick trên không = chạm đất ở tick 45.
            Assert.That(emptyLandTick, Is.EqualTo(45));
            Assert.That(attackLandTick, Is.EqualTo(emptyLandTick));
            Assert.That(attackJump.State.P1.X, Is.EqualTo(startX));
        }

        // Test 8
        [Test]
        public void LandingMidAirAttack_CancelsHitboxOnLandingTick_Landing3TicksThenCanWalk()
        {
            MoveSet moves = CreateNineMoveSet();
            Match match = CreateTrainingMatch(moves);

            // Nhảy thẳng (JumpSquat 1..4, Airborne 5..44, chạm đất ở tick 45).
            match.Tick(new FrameInput(InputButtons.Up), default);
            for (int tick = 2; tick <= 35; tick++)
            {
                match.Tick(default, default);
            }

            // Tick 36: bấm Không Mạnh (startup 9 -> active ở tick 44..48; chạm đất ở tick 45).
            match.Tick(new FrameInput(InputButtons.Heavy), default);
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.AirHeavy));

            for (int tick = 37; tick <= 44; tick++)
            {
                match.Tick(default, default);
            }

            // Tick 44: vẫn trên không, đang active (có hitbox).
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(HitResolver.GetActiveHitbox(match.State.P1).HasValue, Is.True);

            // Tick 45: chạm đất -> đòn bị hủy ngay, không còn hitbox, vào Landing.
            match.Tick(default, default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Landing));
            Assert.That(match.State.P1.CurrentMove, Is.Null);
            Assert.That(HitResolver.GetActiveHitbox(match.State.P1), Is.Null);

            // Landing đúng 3 tick (46, 47, 48): giữ tiến vẫn chưa đi.
            int landX = match.State.P1.X;
            for (int i = 1; i <= 3; i++)
            {
                match.Tick(new FrameInput(InputButtons.Right), default);
                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Landing), $"Landing tick {i}");
                Assert.That(match.State.P1.X, Is.EqualTo(landX), $"Landing tick {i}");
            }

            // Tick 49: hết Landing -> đi được ngay.
            match.Tick(new FrameInput(InputButtons.Right), default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(match.State.P1.X, Is.GreaterThan(landX));
        }

        // Test 9
        [Test]
        public void AirAttackIsHigh_CrouchBackGetsHit_StandingBackBlocks()
        {
            MoveSet moves = CreateNineMoveSet();

            // Giữ xuống-lùi -> bị trúng.
            Match hitMatch = CreateTrainingMatch(moves);
            SetupMidAirAttackAboutToActivate(hitMatch, moves.AirHeavy, AttackStrength.Heavy, p1X: 0, p1Y: 600, p2X: 500);
            hitMatch.Tick(default, new FrameInput(InputButtons.Right | InputButtons.Down));
            Assert.That(hitMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 850));
            Assert.That(hitMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));

            // Giữ lùi đứng -> đỡ được.
            Match blockMatch = CreateTrainingMatch(moves);
            SetupMidAirAttackAboutToActivate(blockMatch, moves.AirHeavy, AttackStrength.Heavy, p1X: 0, p1Y: 600, p2X: 500);
            blockMatch.Tick(default, new FrameInput(InputButtons.Right));
            Assert.That(blockMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(blockMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(blockMatch.State.P2.IsCrouchBlocking, Is.False);
        }

        // Test 10
        [Test]
        public void CrossUp_AirMediumBehindDefender_HoldingAwayFromAttackerBlocks_HoldingTowardGetsHit()
        {
            MoveSet moves = CreateNineMoveSet();

            // P2 đứng ở X = 0 quay trái; P1 ở X = +300, Y = 900, quay phải, tick active đầu của Không Vừa.
            // P2 giữ trái (ra xa P1) -> đỡ được!
            Match blockMatch = CreateTrainingMatch(moves);
            SetupCrossUpScenario(blockMatch, moves.AirMedium);
            blockMatch.Tick(default, new FrameInput(InputButtons.Left));
            Assert.That(blockMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(blockMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(HasEvent(blockMatch, CombatEventType.Blocked), Is.True);

            // P2 giữ phải (hướng về phía P1) -> bị trúng!
            Match hitMatch = CreateTrainingMatch(moves);
            SetupCrossUpScenario(hitMatch, moves.AirMedium);
            hitMatch.Tick(default, new FrameInput(InputButtons.Right));
            Assert.That(hitMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 550));
            Assert.That(hitMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));
            Assert.That(HasEvent(hitMatch, CombatEventType.Hit), Is.True);
        }

        // Test 11
        [Test]
        public void AirHitstun_HasNoHurtboxWhileFalling_CanBeHitAgainAfterLanding()
        {
            Match match = CreateTrainingMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            // P2 bấm Mạnh đứng ở tick 1 (active tick 11..14); P1 bấm Lên ở tick 5 -> bị đánh trên không ở tick 11.
            for (int tick = 1; tick <= 11; tick++)
            {
                FrameInput p1 = tick == 5 ? new FrameInput(InputButtons.Up) : default;
                FrameInput p2 = tick == 1 ? new FrameInput(InputButtons.Heavy) : default;
                match.Tick(p1, p2);
            }

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.AirHitstun));
            Assert.That(match.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth - 900));
            Assert.That(HitResolver.GetHurtbox(match.State.P1), Is.Null);

            // Hết hitstop (11 tick).
            for (int i = 0; i < 11; i++) match.Tick(default, default);

            // Đặt P2 sát ngay P1 và tung Nhẹ trong lúc P1 đang rơi AirHitstun -> KHÔNG trúng.
            FighterState p2Near = new FighterState(match.State.P1.X + 350, 0, false);
            match.State.P2 = p2Near;
            match.Tick(default, new FrameInput(InputButtons.Light));
            for (int i = 0; i < 6; i++)
            {
                match.Tick(default, default);
                if (match.State.P1.Action == FighterAction.AirHitstun)
                {
                    Assert.That(match.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth - 900));
                }
            }

            // Chờ P1 chạm đất xong.
            for (int i = 0; i < 80 && match.State.P1.Y > 0; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Y, Is.EqualTo(0));
            Assert.That(HitResolver.GetHurtbox(match.State.P1).HasValue, Is.True);

            // Sau khi chạm đất, P2 đánh Nhẹ trúng lại bình thường.
            match.State.P2 = new FighterState(match.State.P1.X + 700, 0, false);
            match.Tick(default, new FrameInput(InputButtons.Light));
            for (int i = 0; i < 5; i++) match.Tick(default, default);
            Assert.That(match.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth - 900 - 300));
        }

        // Test 12
        [Test]
        public void RoundEndWhileAirborne_WinnerFallsLandsAndStands_HoldingMoveInputDoesNotWalk()
        {
            MoveSet moves = CreateNineMoveSet();
            Match match = CreateVersusMatch(moves);
            AdvanceThroughIntro(match);

            SetupMidAirAttackAboutToActivate(match, moves.AirHeavy, AttackStrength.Heavy, p1X: 0, p1Y: 800, p2X: 500);
            FighterState p2 = match.State.P2;
            p2.Health = 300;
            match.State.P2 = p2;

            // Tick này Không Mạnh kết liễu P2 -> K.O. và sang RoundEnd.
            match.Tick(default, default);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.RoundEnd));
            Assert.That(match.State.RoundWinner, Is.EqualTo(MatchWinner.Player1));
            Assert.That(match.State.P1.Y, Is.GreaterThan(0));

            bool p1LandedAndStood = false;
            int? xAfterStanding = null;
            FrameInput holdMove = new FrameInput(InputButtons.Right);

            for (int i = 0; i < 200; i++)
            {
                match.Tick(holdMove, holdMove);
                if (match.State.Phase != MatchPhase.RoundEnd)
                {
                    break;
                }

                if (match.State.P1.Y == 0 && match.State.P1.Action == FighterAction.Standing)
                {
                    p1LandedAndStood = true;
                    if (!xAfterStanding.HasValue)
                    {
                        xAfterStanding = match.State.P1.X;
                    }
                    else
                    {
                        Assert.That(match.State.P1.X, Is.EqualTo(xAfterStanding.Value));
                    }
                }
            }

            Assert.That(p1LandedAndStood, Is.True);
        }

        // Test 13
        [Test]
        public void TimeOverWhileJumpingAndAttacking_JumperLandsAndInProgressAttackFinishesWithoutHitting()
        {
            MoveSet moves = CreateNineMoveSet();
            Match match = CreateVersusMatch(moves);
            AdvanceThroughIntro(match);

            // P1 đang nhảy trên không (Y = 700), P2 đứng sát đang ở startup tick 3 của đòn Nhẹ (còn 1 tick là active đè lên P1 nếu chạm đất / hoặc đòn đứng đè lên P1).
            // Dựng P1 đang nhảy (Y = 700, VelY = 0), P2 đang ra Heavy ở startup tick 10 (tick sau active đè lên P1 ở X=0..700).
            FighterState p1 = new FighterState(0, 700, true);
            p1.Action = FighterAction.Airborne;
            p1.ActionTick = 15;
            p1.VelX = 0;
            p1.VelY = 0;
            match.State.P1 = p1;

            FighterState p2 = new FighterState(700, 0, false);
            p2.Action = FighterAction.Attacking;
            p2.ActionTick = moves.Heavy.ActiveStartTick - 1; // tick kế tiếp sẽ active đè lên hurtbox P1!
            p2.CurrentMove = moves.Heavy;
            p2.CurrentMoveStrength = AttackStrength.Heavy;
            p2.CurrentAttackStance = AttackStance.Standing;
            match.State.P2 = p2;

            // Dựng TimerTicks = 1 để tick này hết giờ (chú ý trên tick này P2 mới vào active -> để P2 active ở tick RoundEnd đầu tiên, cho P2 startup - 2).
            p2.ActionTick = moves.Heavy.ActiveStartTick - 2;
            match.State.P2 = p2;
            match.State.TimerTicks = 1;

            // Tick hết giờ: TimeOver -> RoundEnd.
            match.Tick(default, default);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.RoundEnd));
            Assert.That(HasEvent(match, CombatEventType.TimeOver), Is.True);

            int hpAtTimeOverP1 = match.State.P1.Health;
            int hpAtTimeOverP2 = match.State.P2.Health;

            bool p1Landed = false;
            bool p2FinishedAttack = false;

            for (int i = 0; i < 60; i++)
            {
                match.Tick(default, default);
                Assert.That(HasEvent(match, CombatEventType.Hit), Is.False, $"No Hit event in RoundEnd tick {i}");
                Assert.That(HasEvent(match, CombatEventType.Blocked), Is.False, $"No Blocked event in RoundEnd tick {i}");
                Assert.That(match.State.P1.Health, Is.EqualTo(hpAtTimeOverP1));
                Assert.That(match.State.P2.Health, Is.EqualTo(hpAtTimeOverP2));

                if (match.State.P1.Y == 0 && match.State.P1.Action == FighterAction.Standing)
                {
                    p1Landed = true;
                }

                if (match.State.P2.Action == FighterAction.Standing)
                {
                    p2FinishedAttack = true;
                }
            }

            Assert.That(p1Landed, Is.True);
            Assert.That(p2FinishedAttack, Is.True);
        }

        // Test 14
        [Test]
        public void Deterministic3000TicksNineMovesVersus_Seed12345_ProducesIdenticalStateAndEventsEveryTick()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[3000];
            FrameInput[] p2Inputs = new FrameInput[3000];

            for (int i = 0; i < 3000; i++)
            {
                p1Inputs[i] = NextRandomNineMoveInput(rng);
                p2Inputs[i] = NextRandomNineMoveInput(rng);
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

                Assert.That(matchA.State.Phase, Is.EqualTo(matchB.State.Phase), $"Tick {tick + 1} phase");
                Assert.That(matchA.State.RoundNumber, Is.EqualTo(matchB.State.RoundNumber), $"Tick {tick + 1} round");
                Assert.That(matchA.State.TimerTicks, Is.EqualTo(matchB.State.TimerTicks), $"Tick {tick + 1} timer");
            }

            AssertFightersEqual(matchA.State.P1, matchB.State.P1);
            AssertFightersEqual(matchA.State.P2, matchB.State.P2);
            Assert.That(matchA.State.P1RoundWins, Is.EqualTo(matchB.State.P1RoundWins));
            Assert.That(matchA.State.P2RoundWins, Is.EqualTo(matchB.State.P2RoundWins));
            Assert.That(matchA.State.MatchWinner, Is.EqualTo(matchB.State.MatchWinner));
        }

        private static void SetupMidAirAttackAboutToActivate(
            Match match,
            MoveData airMove,
            AttackStrength strength,
            int p1X,
            int p1Y,
            int p2X)
        {
            FighterState p1 = new FighterState(p1X, p1Y, true);
            p1.Action = FighterAction.Attacking;
            p1.ActionTick = airMove.ActiveStartTick - 1;
            p1.CurrentMove = airMove;
            p1.CurrentMoveStrength = strength;
            p1.CurrentAttackStance = AttackStance.Airborne;
            p1.HasUsedAirAttack = true;
            p1.VelX = 0;
            p1.VelY = -10;
            match.State.P1 = p1;
            match.State.P2 = new FighterState(p2X, 0, false);
        }

        private static void SetupCrossUpScenario(Match match, MoveData airMedium)
        {
            // Người 2 ở X = 0 quay trái; người 1 trên không tại X = +300, Y = 900 (> PushMaxHeight = 800) quay phải,
            // tick tiếp theo là tick active đầu tiên của Không Vừa (tại X = +300, Y = 900).
            FighterState p1 = new FighterState(300, 900, true);
            p1.Action = FighterAction.Attacking;
            p1.ActionTick = airMedium.ActiveStartTick - 1;
            p1.CurrentMove = airMedium;
            p1.CurrentMoveStrength = AttackStrength.Medium;
            p1.CurrentAttackStance = AttackStance.Airborne;
            p1.HasUsedAirAttack = true;
            p1.VelX = 0;
            p1.VelY = 0;
            match.State.P1 = p1;

            FighterState p2 = new FighterState(0, 0, false);
            match.State.P2 = p2;
        }

        private static int MeasureCrouchAdvantage(InputButtons attackButton, bool onBlock)
        {
            Match match = CreateTrainingMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            int p1ActionableTick = -1;
            int p2ActionableTick = -1;
            bool connected = false;
            FrameInput p2Guard = new FrameInput(InputButtons.Right | InputButtons.Down);

            for (int tick = 1; tick <= 120; tick++)
            {
                FrameInput p1 = tick == 1 ? new FrameInput(InputButtons.Down | attackButton) : default;
                FrameInput p2 = onBlock && !connected ? p2Guard : default;
                match.Tick(p1, p2);

                FighterAction expectedStun = onBlock ? FighterAction.Blockstun : FighterAction.Hitstun;
                if (!connected && match.State.P2.Action == expectedStun)
                {
                    connected = true;
                }

                if (connected && match.State.HitstopTicks == 0)
                {
                    if (p1ActionableTick < 0 && match.State.P1.Action == FighterAction.Standing)
                    {
                        p1ActionableTick = tick;
                    }

                    if (p2ActionableTick < 0 && match.State.P2.Action == FighterAction.Standing)
                    {
                        p2ActionableTick = tick;
                    }
                }

                if (p1ActionableTick >= 0 && p2ActionableTick >= 0)
                {
                    break;
                }
            }

            Assert.That(connected, Is.True);
            Assert.That(p1ActionableTick, Is.GreaterThan(0));
            Assert.That(p2ActionableTick, Is.GreaterThan(0));
            return p2ActionableTick - p1ActionableTick;
        }

        private static FrameInput NextRandomNineMoveInput(Random rng)
        {
            InputButtons buttons = InputButtons.None;

            int horiz = rng.Next(4);
            if (horiz == 1) buttons |= InputButtons.Left;
            else if (horiz == 2) buttons |= InputButtons.Right;
            else if (horiz == 3) buttons |= InputButtons.Left | InputButtons.Right;

            int vert = rng.Next(5);
            if (vert == 1) buttons |= InputButtons.Up;
            else if (vert == 2 || vert == 3) buttons |= InputButtons.Down;

            int atk = rng.Next(6);
            if (atk == 1) buttons |= InputButtons.Light;
            else if (atk == 2) buttons |= InputButtons.Medium;
            else if (atk == 3) buttons |= InputButtons.Heavy;

            return new FrameInput(buttons);
        }

        private static void AssertFightersEqual(FighterState a, FighterState b)
        {
            Assert.That(a.X, Is.EqualTo(b.X));
            Assert.That(a.Y, Is.EqualTo(b.Y));
            Assert.That(a.FacingRight, Is.EqualTo(b.FacingRight));
            Assert.That(a.Action, Is.EqualTo(b.Action));
            Assert.That(a.ActionTick, Is.EqualTo(b.ActionTick));
            Assert.That(a.VelX, Is.EqualTo(b.VelX));
            Assert.That(a.VelY, Is.EqualTo(b.VelY));
            Assert.That(a.Health, Is.EqualTo(b.Health));
            Assert.That(a.CurrentAttackStance, Is.EqualTo(b.CurrentAttackStance));
            Assert.That(a.HasUsedAirAttack, Is.EqualTo(b.HasUsedAirAttack));
            Assert.That(a.IsCrouchBlocking, Is.EqualTo(b.IsCrouchBlocking));
        }
    }
}
