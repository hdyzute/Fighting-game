using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class CombatAttackTests
    {

        [Test]
        public void InputBuffer_Medium3TicksBeforeActionableFiresImmediately_4TicksBeforeDoesNot()
        {
            // Light tổng 13 tick (tick 1..13), tick được hành động là tick 14.
            // Bấm Vừa ở tick 11 (cách 3 tick) -> ra ngay tick 14.
            MoveSet moves = CreateStandardMoveSet();
            Match bufferedMatch = new Match(moves, moves);
            for (int tick = 1; tick <= 14; tick++)
            {
                FrameInput p1 = tick == 1
                    ? new FrameInput(InputButtons.Light)
                    : tick == 11
                        ? new FrameInput(InputButtons.Medium)
                        : default;
                bufferedMatch.Tick(p1, default);
            }

            Assert.That(bufferedMatch.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(bufferedMatch.State.P1.CurrentMove, Is.SameAs(moves.Medium));
            Assert.That(bufferedMatch.State.P1.ActionTick, Is.EqualTo(1));

            // Bấm Vừa ở tick 10 (cách 4 tick) -> không ra ở tick 14.
            Match tooEarlyMatch = new Match(moves, moves);
            for (int tick = 1; tick <= 14; tick++)
            {
                FrameInput p1 = tick == 1
                    ? new FrameInput(InputButtons.Light)
                    : tick == 10
                        ? new FrameInput(InputButtons.Medium)
                        : default;
                tooEarlyMatch.Tick(p1, default);
            }

            Assert.That(tooEarlyMatch.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(tooEarlyMatch.State.P1.CurrentMove, Is.Null);
        }

        [Test]
        public void HoldLight60Ticks_ExecutesExactlyOneAttack()
        {
            Match match = CreateCombatMatch();
            FrameInput holdLight = new FrameInput(InputButtons.Light);
            int attacksStarted = 0;

            for (int i = 0; i < 60; i++)
            {
                match.Tick(holdLight, default);
                if (match.State.P1.Action == FighterAction.Attacking && match.State.P1.ActionTick == 1)
                {
                    attacksStarted++;
                }
            }

            Assert.That(attacksStarted, Is.EqualTo(1));
        }

        [Test]
        public void PressLightAndHeavySameTick_ExecutesHeavy()
        {
            MoveSet moves = CreateStandardMoveSet();
            Match match = new Match(moves, moves);

            match.Tick(new FrameInput(InputButtons.Light | InputButtons.Heavy), default);

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.Heavy));
        }

        [Test]
        public void TradeHits_BothAt700PressLightSameTick_BothDropTo9700()
        {
            Match match = CreateCombatMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            FrameInput light = new FrameInput(InputButtons.Light);
            match.Tick(light, light);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Health, Is.EqualTo(9700));
            Assert.That(match.State.P2.Health, Is.EqualTo(9700));
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Hitstun));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));
        }

        [Test]
        public void CannotAttackWhileCrouchingAirborneOrHitstun_AndEarlyHitstunPressDoesNotFireAfter()
        {
            // 1. Khi ngồi
            Match crouchMatch = CreateCombatMatch();
            crouchMatch.Tick(new FrameInput(InputButtons.Down), default);
            crouchMatch.Tick(new FrameInput(InputButtons.Down | InputButtons.Light), default);
            Assert.That(crouchMatch.State.P1.Action, Is.EqualTo(FighterAction.Crouching));

            // 2. Khi trên không
            Match airMatch = CreateCombatMatch();
            airMatch.Tick(new FrameInput(InputButtons.Up), default);
            for (int i = 0; i < 4; i++)
            {
                airMatch.Tick(default, default);
            }
            Assert.That(airMatch.State.P1.Action, Is.EqualTo(FighterAction.Airborne));
            airMatch.Tick(new FrameInput(InputButtons.Light), default);
            Assert.That(airMatch.State.P1.Action, Is.EqualTo(FighterAction.Airborne));

            // 3. Khi đang bị đánh + bấm Nhẹ ở tick đầu hitstun thì hết hitstun vẫn không ra đòn
            Match hitstunMatch = CreateCombatMatch();
            hitstunMatch.State.P1 = new FighterState(0, 0, true);
            hitstunMatch.State.P2 = new FighterState(700, 0, false);

            // P2 đánh Light trúng P1 ở tick 4, hitstop 7 tick (tick 5..11).
            hitstunMatch.Tick(default, new FrameInput(InputButtons.Light));
            for (int i = 0; i < 3 + 7; i++)
            {
                hitstunMatch.Tick(default, default);
            }

            // Tick 12: tick đầu hitstun của P1 -> P1 bấm Light.
            hitstunMatch.Tick(new FrameInput(InputButtons.Light), default);
            Assert.That(hitstunMatch.State.P1.Action, Is.EqualTo(FighterAction.Hitstun));
            Assert.That(hitstunMatch.State.P1.ActionTick, Is.EqualTo(1));

            // Chạy hết 12 tick hitstun còn lại + 2 tick sau hitstun.
            for (int i = 0; i < 12; i++)
            {
                hitstunMatch.Tick(default, default);
                Assert.That(hitstunMatch.State.P1.Action, Is.EqualTo(FighterAction.Hitstun));
            }

            hitstunMatch.Tick(default, default);
            Assert.That(hitstunMatch.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(hitstunMatch.State.P1.CurrentMove, Is.Null);
        }

        [Test]
        public void KO_DefenderAt300HealthHitByLight_SetsIsOverWinnerP1_WinnerFreezesAndLoserLaunches()
        {
            Match match = CreateCombatMatch();
            match.State.P1 = new FighterState(0, 0, true);
            FighterState p2 = new FighterState(700, 0, false);
            p2.Health = 300;
            match.State.P2 = p2;

            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P2.Health, Is.EqualTo(0));
            Assert.That(match.State.IsRoundOver, Is.True);
            Assert.That(match.State.RoundWinner, Is.EqualTo(MatchWinner.Player1));

            int koP1X = match.State.P1.X;
            int koP2X = match.State.P2.X;

            for (int i = 0; i < 60; i++)
            {
                match.Tick(new FrameInput(InputButtons.Right), new FrameInput(InputButtons.Left));
                // Người thắng đứng yên, không nhận input.
                Assert.That(match.State.P1.X, Is.EqualTo(koP1X));
            }

            // Sau 40 tick đứng hình, người thua đã bị hất văng ra xa khỏi vị trí K.O.
            Assert.That(match.State.P2.X, Is.GreaterThan(koP2X));
        }

        [Test]
        public void AntiAirHeavyHit_SetsAirHitstunDeals900AndLandsIntoLanding()
        {
            Match match = CreateCombatMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            // P1 bấm Mạnh ở tick 1 (active tick 11..14).
            // P2 bấm Lên ở tick 5 (JumpSquat 5..8, Airborne từ tick 9 -> ở tick 11 có Y = 456).
            for (int tick = 1; tick <= 11; tick++)
            {
                FrameInput p1 = tick == 1 ? new FrameInput(InputButtons.Heavy) : default;
                FrameInput p2 = tick == 5 ? new FrameInput(InputButtons.Up) : default;
                match.Tick(p1, p2);
            }

            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.AirHitstun));
            Assert.That(match.State.P2.Health, Is.EqualTo(9100));
            Assert.That(match.State.P2.VelX, Is.EqualTo(CombatConfig.AirHitVelX));
            Assert.That(match.State.P2.VelY, Is.EqualTo(0));
            Assert.That(match.State.P2.Y, Is.GreaterThan(0));

            bool reachedLanding = false;
            for (int i = 0; i < 80; i++)
            {
                match.Tick(default, default);
                if (match.State.P2.Action == FighterAction.Landing)
                {
                    Assert.That(match.State.P2.Y, Is.EqualTo(0));
                    reachedLanding = true;
                    break;
                }
            }

            Assert.That(reachedLanding, Is.True);
        }

        [Test]
        public void Deterministic600TicksWithAttacks_Seed12345_ProducesIdenticalFullStateIncludingHealth()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[600];
            FrameInput[] p2Inputs = new FrameInput[600];

            for (int i = 0; i < 600; i++)
            {
                p1Inputs[i] = NextRandomCombatInput(rng);
                p2Inputs[i] = NextRandomCombatInput(rng);
            }

            Match matchA = CreateCombatMatch();
            Match matchB = CreateCombatMatch();

            for (int i = 0; i < 600; i++)
            {
                matchA.Tick(p1Inputs[i], p2Inputs[i]);
                matchB.Tick(p1Inputs[i], p2Inputs[i]);
            }

            Assert.That(matchA.State.Tick, Is.EqualTo(matchB.State.Tick));
            Assert.That(matchA.State.HitstopTicks, Is.EqualTo(matchB.State.HitstopTicks));
            Assert.That(matchA.State.IsRoundOver, Is.EqualTo(matchB.State.IsRoundOver));
            Assert.That(matchA.State.RoundWinner, Is.EqualTo(matchB.State.RoundWinner));
            TestMatchHelpers.AssertFightersEqual(matchA.State.P1, matchB.State.P1);
            TestMatchHelpers.AssertFightersEqual(matchA.State.P2, matchB.State.P2);
        }

    }
}
