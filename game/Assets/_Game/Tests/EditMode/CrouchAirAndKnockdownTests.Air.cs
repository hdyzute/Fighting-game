using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class CrouchAirAndKnockdownTests
    {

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
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet(400, 600);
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
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet(400, 600);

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
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet(400, 600);

            // P2 đứng ở X = 0 quay trái; P1 ở X = +300, Y = 900, quay phải, tick active đầu của Không Vừa.
            // P2 giữ trái (ra xa P1) -> đỡ được!
            Match blockMatch = CreateTrainingMatch(moves);
            SetupCrossUpScenario(blockMatch, moves.AirMedium);
            blockMatch.Tick(default, new FrameInput(InputButtons.Left));
            Assert.That(blockMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(blockMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(TestMatchHelpers.HasEvent(blockMatch, CombatEventType.Blocked), Is.True);

            // P2 giữ phải (hướng về phía P1) -> bị trúng!
            Match hitMatch = CreateTrainingMatch(moves);
            SetupCrossUpScenario(hitMatch, moves.AirMedium);
            hitMatch.Tick(default, new FrameInput(InputButtons.Right));
            Assert.That(hitMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 550));
            Assert.That(hitMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));
            Assert.That(TestMatchHelpers.HasEvent(hitMatch, CombatEventType.Hit), Is.True);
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
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet(400, 600);
            Match match = CreateVersusMatch(moves);
            TestMatchHelpers.AdvanceThroughIntro(match);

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
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet(400, 600);
            Match match = CreateVersusMatch(moves);
            TestMatchHelpers.AdvanceThroughIntro(match);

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
            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.TimeOver), Is.True);

            int hpAtTimeOverP1 = match.State.P1.Health;
            int hpAtTimeOverP2 = match.State.P2.Health;

            bool p1Landed = false;
            bool p2FinishedAttack = false;

            for (int i = 0; i < 60; i++)
            {
                match.Tick(default, default);
                Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.Hit), Is.False, $"No Hit event in RoundEnd tick {i}");
                Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.Blocked), Is.False, $"No Blocked event in RoundEnd tick {i}");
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

            TestMatchHelpers.AssertFightersEqual(matchA.State.P1, matchB.State.P1);
            TestMatchHelpers.AssertFightersEqual(matchA.State.P2, matchB.State.P2);
            Assert.That(matchA.State.P1RoundWins, Is.EqualTo(matchB.State.P1RoundWins));
            Assert.That(matchA.State.P2RoundWins, Is.EqualTo(matchB.State.P2RoundWins));
            Assert.That(matchA.State.MatchWinner, Is.EqualTo(matchB.State.MatchWinner));
        }

    }
}
