using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class CombatEventTests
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
        public void LightHit_EmitsSingleHitEventWithLightStrengthAndExactOverlapCenter()
        {
            Match match = CreateCombatMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            // Tự tính tâm giao nhau:
            // Light hitbox (P1 X=0, facing right): [100, 600] x [1000, 1300]
            // Standing hurtbox (P2 X=700, W=700): [350, 1050] x [0, 1800]
            // Giao nhau: X=[350, 600] -> tâm 475, Y=[1000, 1300] -> tâm 1150
            int expectedX = (350 + 600) / 2;
            int expectedY = (1000 + 1300) / 2;

            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int tick = 2; tick <= 4; tick++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.Events.Count, Is.EqualTo(1));
            CombatEvent ev = match.Events[0];
            Assert.That(ev.Type, Is.EqualTo(CombatEventType.Hit));
            Assert.That(ev.Player, Is.EqualTo(1));
            Assert.That(ev.Target, Is.EqualTo(2));
            Assert.That(ev.Strength, Is.EqualTo(AttackStrength.Light));
            Assert.That(ev.X, Is.EqualTo(expectedX));
            Assert.That(ev.Y, Is.EqualTo(expectedY));
            Assert.That(ev.Tick, Is.EqualTo(4));
        }

        [Test]
        public void TradeHit_EmitsTwoHitEventsInSameTick()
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

            int hitCount = 0;
            for (int i = 0; i < match.Events.Count; i++)
            {
                if (match.Events[i].Type == CombatEventType.Hit)
                {
                    hitCount++;
                }
            }

            Assert.That(hitCount, Is.EqualTo(2));
        }

        [Test]
        public void DuringSevenTicksOfHitstop_NoEventsAreEmitted()
        {
            Match match = CreateCombatMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.HitstopTicks, Is.EqualTo(7));

            for (int i = 1; i <= 7; i++)
            {
                match.Tick(new FrameInput(InputButtons.Light), new FrameInput(InputButtons.Up));
                Assert.That(match.Events.Count, Is.EqualTo(0), $"Hitstop tick {i}");
            }
        }

        [Test]
        public void AttackStarted_EmittedOnlyOnFirstTickOfAttack()
        {
            Match match = CreateCombatMatch();

            match.Tick(new FrameInput(InputButtons.Medium), default);
            Assert.That(match.Events.Count, Is.EqualTo(1));
            Assert.That(match.Events[0].Type, Is.EqualTo(CombatEventType.AttackStarted));
            Assert.That(match.Events[0].Player, Is.EqualTo(1));
            Assert.That(match.Events[0].Strength, Is.EqualTo(AttackStrength.Medium));

            for (int tick = 2; tick <= 23; tick++)
            {
                match.Tick(default, default);
                for (int i = 0; i < match.Events.Count; i++)
                {
                    Assert.That(match.Events[i].Type, Is.Not.EqualTo(CombatEventType.AttackStarted), $"Tick {tick}");
                }
            }
        }

        [Test]
        public void SingleJump_EmitsJumpStartedOnceAndLandedOnce()
        {
            Match match = CreateCombatMatch();

            int jumpStartedCount = 0;
            int landedCount = 0;

            for (int tick = 1; tick <= 55; tick++)
            {
                FrameInput p1 = tick == 1 ? new FrameInput(InputButtons.Up) : default;
                match.Tick(p1, default);

                for (int i = 0; i < match.Events.Count; i++)
                {
                    if (match.Events[i].Type == CombatEventType.JumpStarted) jumpStartedCount++;
                    if (match.Events[i].Type == CombatEventType.Landed) landedCount++;
                }
            }

            Assert.That(jumpStartedCount, Is.EqualTo(1));
            Assert.That(landedCount, Is.EqualTo(1));
        }

        [Test]
        public void KO_EmitsKOEvent_40TickHitstop_ThenLaunchesLoser_ThenKnockedDownWithLandedEvent()
        {
            Match match = CreateCombatMatch();
            match.State.P1 = new FighterState(0, 0, true);
            FighterState p2 = new FighterState(700, 0, false);
            p2.Health = 300;
            match.State.P2 = p2;

            // Tick 1..4: đòn nhẹ kết liễu P2 ở tick 4.
            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, default);
            }

            bool sawKoEvent = false;
            for (int i = 0; i < match.Events.Count; i++)
            {
                if (match.Events[i].Type == CombatEventType.KO)
                {
                    sawKoEvent = true;
                    Assert.That(match.Events[i].Player, Is.EqualTo(1));
                    Assert.That(match.Events[i].Target, Is.EqualTo(2));
                }
            }

            Assert.That(sawKoEvent, Is.True);
            Assert.That(match.State.HitstopTicks, Is.EqualTo(CombatConfig.KoHitstop));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KoLaunched));

            int koP2X = match.State.P2.X;
            int koP1X = match.State.P1.X;

            // Đứng hình đúng 40 tick: không sự kiện, không dịch chuyển.
            for (int i = 1; i <= 40; i++)
            {
                match.Tick(new FrameInput(InputButtons.Right), new FrameInput(InputButtons.Left));
                Assert.That(match.Events.Count, Is.EqualTo(0), $"KO hitstop tick {i}");
                Assert.That(match.State.P1.X, Is.EqualTo(koP1X));
                Assert.That(match.State.P2.X, Is.EqualTo(koP2X));
                Assert.That(match.State.P2.Y, Is.EqualTo(0));
            }

            // Tick đầu sau hitstop: người thua bay lên (Y > 0) và dịch ra xa người thắng.
            match.Tick(default, default);
            Assert.That(match.State.P2.Y, Is.GreaterThan(0));
            Assert.That(match.State.P2.X, Is.GreaterThan(koP2X));
            Assert.That(match.State.P1.X, Is.EqualTo(koP1X));

            // Tiếp tục đến khi chạm đất -> KnockedDown + sự kiện Landed.
            bool sawKoLanded = false;
            for (int i = 0; i < 80; i++)
            {
                match.Tick(default, default);
                Assert.That(match.State.P1.X, Is.EqualTo(koP1X));

                for (int e = 0; e < match.Events.Count; e++)
                {
                    if (match.Events[e].Type == CombatEventType.Landed && match.Events[e].Player == 2)
                    {
                        sawKoLanded = true;
                        Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
                        Assert.That(match.State.P2.Y, Is.EqualTo(0));
                    }
                }

                if (sawKoLanded)
                {
                    break;
                }
            }

            Assert.That(sawKoLanded, Is.True);
        }

        [Test]
        public void Deterministic600TicksWithEvents_Seed12345_ProducesIdenticalEventsEveryTick()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[600];
            FrameInput[] p2Inputs = new FrameInput[600];

            for (int i = 0; i < 600; i++)
            {
                p1Inputs[i] = NextRandomInput(rng);
                p2Inputs[i] = NextRandomInput(rng);
            }

            Match matchA = CreateCombatMatch();
            Match matchB = CreateCombatMatch();

            for (int tick = 0; tick < 600; tick++)
            {
                matchA.Tick(p1Inputs[tick], p2Inputs[tick]);
                matchB.Tick(p1Inputs[tick], p2Inputs[tick]);

                Assert.That(matchA.Events.Count, Is.EqualTo(matchB.Events.Count), $"Tick {tick + 1} event count");
                for (int e = 0; e < matchA.Events.Count; e++)
                {
                    Assert.That(matchA.Events[e], Is.EqualTo(matchB.Events[e]), $"Tick {tick + 1} event {e}");
                }
            }
        }

        private static FrameInput NextRandomInput(Random rng)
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
    }
}
