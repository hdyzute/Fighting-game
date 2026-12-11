using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class CombatAttackTests
    {
        private static MoveSet CreateStandardMoveSet()
        {
            MoveData light = new MoveData(
                startup: 4, active: 3, recovery: 7,
                damage: 300, hitstun: 13, hitstop: 7, pushback: 400,
                hitbox: new Box(350, 1000, 500, 300));

            MoveData medium = new MoveData(
                startup: 7, active: 3, recovery: 14,
                damage: 600, hitstun: 21, hitstop: 9, pushback: 600,
                hitbox: new Box(450, 800, 600, 400));

            MoveData heavy = new MoveData(
                startup: 11, active: 4, recovery: 20,
                damage: 900, hitstun: 25, hitstop: 11, pushback: 900,
                hitbox: new Box(550, 900, 700, 400));

            return new MoveSet(light, medium, heavy);
        }

        private static Match CreateCombatMatch()
        {
            MoveSet moves = CreateStandardMoveSet();
            return new Match(moves, moves);
        }

        [Test]
        public void LightAttackWhiff_HitboxActiveOnTicks4To6_ReturnsToStandingAfter13Ticks()
        {
            Match match = CreateCombatMatch();

            for (int tick = 1; tick <= 13; tick++)
            {
                FrameInput p1 = tick == 1 ? new FrameInput(InputButtons.Light) : default;
                match.Tick(p1, default);

                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Attacking), $"Tick {tick}");
                bool expectedActive = tick >= 4 && tick <= 6;
                Assert.That(HitResolver.GetActiveHitbox(match.State.P1).HasValue, Is.EqualTo(expectedActive), $"Tick {tick}");
            }

            // Sau đúng 13 tick của đòn, tick kế tiếp về Standing.
            match.Tick(default, default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Standing));
        }

        [Test]
        public void LightAttackRange_HitsAt949_MissesAt950()
        {
            Match hitMatch = CreateCombatMatch();
            hitMatch.State.P1 = new FighterState(0, 0, true);
            hitMatch.State.P2 = new FighterState(949, 0, false);

            hitMatch.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++)
            {
                hitMatch.Tick(default, default);
            }

            Assert.That(hitMatch.State.P2.Health, Is.EqualTo(9700));

            Match missMatch = CreateCombatMatch();
            missMatch.State.P1 = new FighterState(0, 0, true);
            missMatch.State.P2 = new FighterState(950, 0, false);

            missMatch.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 13; i++)
            {
                missMatch.Tick(default, default);
            }

            Assert.That(missMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
        }

        [Test]
        public void Damage_LightLeaves9700_MediumLeaves9400_HeavyLeaves9100()
        {
            Assert.That(RunSingleHitAndGetDefenderHealth(InputButtons.Light), Is.EqualTo(9700));
            Assert.That(RunSingleHitAndGetDefenderHealth(InputButtons.Medium), Is.EqualTo(9400));
            Assert.That(RunSingleHitAndGetDefenderHealth(InputButtons.Heavy), Is.EqualTo(9100));
        }

        [Test]
        public void SingleMove_HitsOnlyOnceAcrossAllActiveTicks()
        {
            Match match = CreateCombatMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            match.Tick(new FrameInput(InputButtons.Heavy), default);
            for (int i = 0; i < 50; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P2.Health, Is.EqualTo(9100));
        }

        [Test]
        public void Hitstop_AfterLightHits_Next7TicksFreezeStateWhileTickIncrements()
        {
            Match match = CreateCombatMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            // Tick 1..4: Light trúng ở tick 4.
            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.HitstopTicks, Is.EqualTo(7));

            int frozenP1X = match.State.P1.X;
            int frozenP2X = match.State.P2.X;
            FighterAction frozenP1Action = match.State.P1.Action;
            FighterAction frozenP2Action = match.State.P2.Action;
            int frozenP1ActionTick = match.State.P1.ActionTick;
            int frozenP2ActionTick = match.State.P2.ActionTick;
            int tickAtHit = match.State.Tick;

            for (int i = 1; i <= 7; i++)
            {
                match.Tick(new FrameInput(InputButtons.Right), new FrameInput(InputButtons.Left));

                Assert.That(match.State.Tick, Is.EqualTo(tickAtHit + i));
                Assert.That(match.State.P1.X, Is.EqualTo(frozenP1X));
                Assert.That(match.State.P2.X, Is.EqualTo(frozenP2X));
                Assert.That(match.State.P1.Action, Is.EqualTo(frozenP1Action));
                Assert.That(match.State.P2.Action, Is.EqualTo(frozenP2Action));
                Assert.That(match.State.P1.ActionTick, Is.EqualTo(frozenP1ActionTick));
                Assert.That(match.State.P2.ActionTick, Is.EqualTo(frozenP2ActionTick));
            }
        }

        [Test]
        public void FrameAdvantage_OnFirstActiveHit_LightPlus4_MediumPlus5_HeavyPlus2()
        {
            Assert.That(MeasureFrameAdvantage(InputButtons.Light), Is.EqualTo(4));
            Assert.That(MeasureFrameAdvantage(InputButtons.Medium), Is.EqualTo(5));
            Assert.That(MeasureFrameAdvantage(InputButtons.Heavy), Is.EqualTo(2));
        }

        [Test]
        public void PushbackMidStage_AfterLightHit_DefenderMovesBack400_AttackerUnmoved()
        {
            Match match = CreateCombatMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 40; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.X, Is.EqualTo(0));
            Assert.That(match.State.P2.X, Is.EqualTo(1100));
        }

        [Test]
        public void PushbackCorner_DefenderAt7500_StaysAt7500_AttackerPushedBack400()
        {
            Match match = CreateCombatMatch();
            match.State.P1 = new FighterState(6900, 0, true);
            match.State.P2 = new FighterState(7500, 0, false);

            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 40; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P2.X, Is.EqualTo(7500));
            Assert.That(match.State.P1.X, Is.EqualTo(6500));
        }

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
            AssertFightersIdentical(matchA.State.P1, matchB.State.P1);
            AssertFightersIdentical(matchA.State.P2, matchB.State.P2);
        }

        private static int RunSingleHitAndGetDefenderHealth(InputButtons attackButton)
        {
            Match match = CreateCombatMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            match.Tick(new FrameInput(attackButton), default);
            for (int i = 0; i < 15; i++)
            {
                match.Tick(default, default);
            }

            return match.State.P2.Health;
        }

        private static int MeasureFrameAdvantage(InputButtons attackButton)
        {
            Match match = CreateCombatMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            int p1ActionableTick = -1;
            int p2ActionableTick = -1;
            bool hitLanded = false;

            for (int tick = 1; tick <= 120; tick++)
            {
                FrameInput p1 = tick == 1 ? new FrameInput(attackButton) : default;
                match.Tick(p1, default);

                if (!hitLanded && match.State.P2.Action == FighterAction.Hitstun)
                {
                    hitLanded = true;
                }

                if (hitLanded && match.State.HitstopTicks == 0)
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

            Assert.That(hitLanded, Is.True);
            Assert.That(p1ActionableTick, Is.GreaterThan(0));
            Assert.That(p2ActionableTick, Is.GreaterThan(0));
            return p2ActionableTick - p1ActionableTick;
        }

        private static FrameInput NextRandomCombatInput(Random rng)
        {
            InputButtons buttons = InputButtons.None;

            int horiz = rng.Next(4);
            if (horiz == 1) buttons |= InputButtons.Left;
            else if (horiz == 2) buttons |= InputButtons.Right;
            else if (horiz == 3) buttons |= InputButtons.Left | InputButtons.Right;

            int vert = rng.Next(8);
            if (vert == 1) buttons |= InputButtons.Up;
            else if (vert == 2) buttons |= InputButtons.Down;

            int atk = rng.Next(10);
            if (atk == 1) buttons |= InputButtons.Light;
            else if (atk == 2) buttons |= InputButtons.Medium;
            else if (atk == 3) buttons |= InputButtons.Heavy;
            else if (atk == 4) buttons |= InputButtons.Light | InputButtons.Heavy;

            return new FrameInput(buttons);
        }

        private static void AssertFightersIdentical(FighterState a, FighterState b)
        {
            Assert.That(a.X, Is.EqualTo(b.X));
            Assert.That(a.Y, Is.EqualTo(b.Y));
            Assert.That(a.FacingRight, Is.EqualTo(b.FacingRight));
            Assert.That(a.Action, Is.EqualTo(b.Action));
            Assert.That(a.ActionTick, Is.EqualTo(b.ActionTick));
            Assert.That(a.VelX, Is.EqualTo(b.VelX));
            Assert.That(a.VelY, Is.EqualTo(b.VelY));
            Assert.That(a.Health, Is.EqualTo(b.Health));
            Assert.That(a.HasHitCurrentMove, Is.EqualTo(b.HasHitCurrentMove));
        }
    }
}
