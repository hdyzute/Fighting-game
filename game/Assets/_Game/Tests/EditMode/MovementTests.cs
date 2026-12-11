using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class MovementTests
    {
        [Test]
        public void P1_HoldForward60Ticks_IncreasesXBy3000()
        {
            Match match = new Match();
            int startX = match.State.P1.X;
            FrameInput forward = new FrameInput(InputButtons.Right);

            for (int i = 0; i < 60; i++)
            {
                match.Tick(forward, default);
            }

            Assert.That(match.State.P1.X - startX, Is.EqualTo(3000));
        }

        [Test]
        public void P1_HoldBackward60Ticks_DecreasesXBy2400()
        {
            Match match = new Match();
            int startX = match.State.P1.X;
            FrameInput backward = new FrameInput(InputButtons.Left);

            for (int i = 0; i < 60; i++)
            {
                match.Tick(backward, default);
            }

            Assert.That(startX - match.State.P1.X, Is.EqualTo(2400));
        }

        [Test]
        public void HoldLeftAndRightSimultaneously_DoesNotMove()
        {
            Match match = new Match();
            int startP1X = match.State.P1.X;
            int startP2X = match.State.P2.X;
            FrameInput both = new FrameInput(InputButtons.Left | InputButtons.Right);

            for (int i = 0; i < 30; i++)
            {
                match.Tick(both, both);
            }

            Assert.That(match.State.P1.X, Is.EqualTo(startP1X));
            Assert.That(match.State.P2.X, Is.EqualTo(startP2X));
        }

        [Test]
        public void BothWalkTowardEachOther200Ticks_DistanceNeverBelow600()
        {
            Match match = new Match();
            FrameInput p1Forward = new FrameInput(InputButtons.Right);
            FrameInput p2Forward = new FrameInput(InputButtons.Left);

            for (int i = 0; i < 200; i++)
            {
                match.Tick(p1Forward, p2Forward);
                int distance = Math.Abs(match.State.P2.X - match.State.P1.X);
                Assert.That(distance, Is.GreaterThanOrEqualTo(MoveConfig.PushboxWidth));
            }
        }

        [Test]
        public void PushOpponentIntoCorner_OpponentStopsAtStageEdgeAndDistanceIs600()
        {
            Match match = new Match();
            FrameInput p1Forward = new FrameInput(InputButtons.Right);

            for (int i = 0; i < 350; i++)
            {
                match.Tick(p1Forward, default);
                Assert.That(match.State.P1.X, Is.InRange(MoveConfig.StageMinX, MoveConfig.StageMaxX));
                Assert.That(match.State.P2.X, Is.InRange(MoveConfig.StageMinX, MoveConfig.StageMaxX));
            }

            Assert.That(match.State.P2.X, Is.EqualTo(MoveConfig.StageMaxX));
            Assert.That(match.State.P2.X - match.State.P1.X, Is.EqualTo(MoveConfig.PushboxWidth));
        }

        [Test]
        public void BothWalkBackward_DistanceNeverExceeds7000()
        {
            Match match = new Match();
            FrameInput p1Backward = new FrameInput(InputButtons.Left);
            FrameInput p2Backward = new FrameInput(InputButtons.Right);

            for (int i = 0; i < 120; i++)
            {
                match.Tick(p1Backward, p2Backward);
                int distance = Math.Abs(match.State.P2.X - match.State.P1.X);
                Assert.That(distance, Is.LessThanOrEqualTo(MoveConfig.MaxFighterDistance));
            }

            Assert.That(Math.Abs(match.State.P2.X - match.State.P1.X), Is.EqualTo(MoveConfig.MaxFighterDistance));
        }

        [Test]
        public void PlaceP1RightOfP2_AfterOneTick_BothSwapFacing()
        {
            Match match = new Match();
            match.State.P1 = new FighterState(2000, 0, true);
            match.State.P2 = new FighterState(-2000, 0, false);

            match.Tick(default, default);

            Assert.That(match.State.P1.FacingRight, Is.False);
            Assert.That(match.State.P2.FacingRight, Is.True);
        }

        [Test]
        public void WhenP1FacingLeft_LeftIsForward50AndRightIsBackward40()
        {
            Match match = new Match();
            match.State.P1 = new FighterState(2000, 0, false);
            match.State.P2 = new FighterState(-2000, 0, true);

            match.Tick(new FrameInput(InputButtons.Left), default);
            Assert.That(match.State.P1.X, Is.EqualTo(1950));

            match.Tick(new FrameInput(InputButtons.Right), default);
            Assert.That(match.State.P1.X, Is.EqualTo(1990));
        }

        [Test]
        public void SameInputSequence300TicksRunTwice_ProducesIdenticalFinalState()
        {
            FrameInput[] p1Inputs = new FrameInput[300];
            FrameInput[] p2Inputs = new FrameInput[300];

            for (int i = 0; i < 300; i++)
            {
                if (i < 70)
                {
                    p1Inputs[i] = new FrameInput(InputButtons.Right);
                    p2Inputs[i] = new FrameInput(InputButtons.Left);
                }
                else if (i < 130)
                {
                    p1Inputs[i] = new FrameInput(InputButtons.Left);
                    p2Inputs[i] = new FrameInput(InputButtons.Right);
                }
                else if (i < 180)
                {
                    p1Inputs[i] = new FrameInput(InputButtons.Left | InputButtons.Right);
                    p2Inputs[i] = new FrameInput(InputButtons.Left);
                }
                else if (i < 250)
                {
                    p1Inputs[i] = new FrameInput(InputButtons.Right);
                    p2Inputs[i] = default;
                }
                else
                {
                    p1Inputs[i] = new FrameInput(InputButtons.Left);
                    p2Inputs[i] = new FrameInput(InputButtons.Left);
                }
            }

            Match matchA = new Match();
            Match matchB = new Match();

            for (int i = 0; i < 300; i++)
            {
                matchA.Tick(p1Inputs[i], p2Inputs[i]);
                matchB.Tick(p1Inputs[i], p2Inputs[i]);
            }

            Assert.That(matchA.State.Tick, Is.EqualTo(matchB.State.Tick));
            Assert.That(matchA.State.P1.X, Is.EqualTo(matchB.State.P1.X));
            Assert.That(matchA.State.P1.Y, Is.EqualTo(matchB.State.P1.Y));
            Assert.That(matchA.State.P1.FacingRight, Is.EqualTo(matchB.State.P1.FacingRight));
            Assert.That(matchA.State.P2.X, Is.EqualTo(matchB.State.P2.X));
            Assert.That(matchA.State.P2.Y, Is.EqualTo(matchB.State.P2.Y));
            Assert.That(matchA.State.P2.FacingRight, Is.EqualTo(matchB.State.P2.FacingRight));
        }

        [Test]
        public void Clone_ThenAdvanceOriginal_CloneRemainsUnchanged()
        {
            Match match = new Match();
            match.Tick(new FrameInput(InputButtons.Right), new FrameInput(InputButtons.Left));

            MatchState snapshot = match.State.Clone();
            int expectedTick = snapshot.Tick;
            int expectedP1X = snapshot.P1.X;
            int expectedP2X = snapshot.P2.X;
            bool expectedP1Facing = snapshot.P1.FacingRight;
            bool expectedP2Facing = snapshot.P2.FacingRight;

            for (int i = 0; i < 30; i++)
            {
                match.Tick(new FrameInput(InputButtons.Right), new FrameInput(InputButtons.Right));
            }

            Assert.That(snapshot.Tick, Is.EqualTo(expectedTick));
            Assert.That(snapshot.P1.X, Is.EqualTo(expectedP1X));
            Assert.That(snapshot.P2.X, Is.EqualTo(expectedP2X));
            Assert.That(snapshot.P1.FacingRight, Is.EqualTo(expectedP1Facing));
            Assert.That(snapshot.P2.FacingRight, Is.EqualTo(expectedP2Facing));
            Assert.That(match.State.Tick, Is.Not.EqualTo(snapshot.Tick));
            Assert.That(match.State.P1.X, Is.Not.EqualTo(snapshot.P1.X));
        }
    }
}
