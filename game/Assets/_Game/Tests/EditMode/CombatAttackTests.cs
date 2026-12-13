using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class CombatAttackTests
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

    }
}
