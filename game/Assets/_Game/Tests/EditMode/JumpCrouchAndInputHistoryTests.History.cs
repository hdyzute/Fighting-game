using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class JumpCrouchAndInputHistoryTests
    {

        [Test]
        public void HoldDown_CrouchesWithoutWalking_ReleaseReturnsToStanding()
        {
            Match match = new Match();
            int startX = match.State.P1.X;

            match.Tick(new FrameInput(InputButtons.Down), default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Crouching));
            Assert.That(match.State.P1.X, Is.EqualTo(startX));

            for (int i = 0; i < 10; i++)
            {
                match.Tick(new FrameInput(InputButtons.Down | InputButtons.Right), default);
                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Crouching));
                Assert.That(match.State.P1.X, Is.EqualTo(startX));
            }

            for (int i = 0; i < 10; i++)
            {
                match.Tick(new FrameInput(InputButtons.Down | InputButtons.Left), default);
                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Crouching));
                Assert.That(match.State.P1.X, Is.EqualTo(startX));
            }

            match.Tick(default, default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Standing));
        }

        [Test]
        public void HoldUpAndDownSimultaneously_NeitherJumpsNorCrouches()
        {
            Match match = new Match();
            FrameInput upDown = new FrameInput(InputButtons.Up | InputButtons.Down);

            for (int i = 0; i < 10; i++)
            {
                match.Tick(upDown, default);
                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Standing));
                Assert.That(match.State.P1.Y, Is.EqualTo(0));
                Assert.That(match.State.P1.VelY, Is.EqualTo(0));
            }
        }

        [Test]
        public void JumpOverOpponent_LandsAt845_KeepsFacingInAir_FlipsOnLand_OpponentFlipsImmediately()
        {
            Match match = new Match();
            match.State.P1 = new FighterState(-1000, 0, true);
            match.State.P2 = new FighterState(0, 0, false);

            // 4 tick JumpSquat với nhảy tới.
            match.Tick(new FrameInput(InputButtons.Up | InputButtons.Right), default);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, default);
            }

            bool sawP2FlipWhileP1Airborne = false;

            // 41 tick trên không (tick 41 là chạm đất).
            for (int i = 1; i <= 41; i++)
            {
                match.Tick(default, default);

                if (i < 41)
                {
                    Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Airborne));
                    Assert.That(match.State.P1.FacingRight, Is.True);

                    if (match.State.P1.X > match.State.P2.X)
                    {
                        Assert.That(match.State.P2.FacingRight, Is.True);
                        sawP2FlipWhileP1Airborne = true;
                    }
                }
            }

            Assert.That(sawP2FlipWhileP1Airborne, Is.True);
            Assert.That(match.State.P1.Y, Is.EqualTo(0));
            Assert.That(match.State.P1.X, Is.EqualTo(845));
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Landing));
            Assert.That(match.State.P1.FacingRight, Is.False);
            Assert.That(match.State.P2.FacingRight, Is.True);
        }

        [Test]
        public void NeutralJump_OpponentWalksUnderneath_DistanceBelow600InAirAndSeparatedAfterLanding()
        {
            Match match = new Match();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);

            bool sawDistanceBelow600 = false;
            bool p1HasLanded = false;

            for (int tick = 1; tick <= 80; tick++)
            {
                FrameInput p1Input = tick == 1 ? new FrameInput(InputButtons.Up) : default;
                FrameInput p2Input = new FrameInput(match.State.P2.FacingRight ? InputButtons.Right : InputButtons.Left);

                match.Tick(p1Input, p2Input);

                int distance = Math.Abs(match.State.P2.X - match.State.P1.X);
                Assert.That(match.State.P1.X, Is.InRange(MoveConfig.StageMinX, MoveConfig.StageMaxX));
                Assert.That(match.State.P2.X, Is.InRange(MoveConfig.StageMinX, MoveConfig.StageMaxX));

                if (tick == 4 + 41)
                {
                    p1HasLanded = true;
                }

                if (!p1HasLanded)
                {
                    if (distance < MoveConfig.PushboxWidth)
                    {
                        sawDistanceBelow600 = true;
                    }
                }
                else
                {
                    Assert.That(distance, Is.GreaterThanOrEqualTo(MoveConfig.PushboxWidth));
                }
            }

            Assert.That(sawDistanceBelow600, Is.True);
        }

        [Test]
        public void InputHistory_WasPressed_TrueFor4TicksFromPressThenFalseWhileHeld()
        {
            Match match = new Match();

            // Tick 1..9: không bấm.
            for (int tick = 1; tick <= 9; tick++)
            {
                match.Tick(default, default);
                Assert.That(match.State.P1InputHistory.WasPressed(InputButtons.Light, 4), Is.False);
            }

            // Tick 10: bấm Light rồi giữ liên tục.
            FrameInput holdLight = new FrameInput(InputButtons.Light);
            for (int tick = 10; tick <= 13; tick++)
            {
                match.Tick(holdLight, default);
                Assert.That(match.State.P1InputHistory.WasPressed(InputButtons.Light, 4), Is.True, $"Tick {tick}");
            }

            // Từ tick 14 trở đi giữ liên tục không tính là bấm lại.
            for (int tick = 14; tick <= 20; tick++)
            {
                match.Tick(holdLight, default);
                Assert.That(match.State.P1InputHistory.WasPressed(InputButtons.Light, 4), Is.False, $"Tick {tick}");
            }

            // Thả rồi bấm lại thì tính là bấm mới.
            match.Tick(default, default);
            Assert.That(match.State.P1InputHistory.WasPressed(InputButtons.Light, 4), Is.False);

            match.Tick(holdLight, default);
            Assert.That(match.State.P1InputHistory.WasPressed(InputButtons.Light, 4), Is.True);
        }

        [Test]
        public void Clone_ThenAdvanceOriginal_ClonedInputHistoryRemainsUnchanged()
        {
            Match match = new Match();
            for (int i = 0; i < 5; i++)
            {
                match.Tick(default, default);
            }

            match.Tick(new FrameInput(InputButtons.Light), new FrameInput(InputButtons.Medium));
            MatchState snapshot = match.State.Clone();

            for (int i = 0; i < 15; i++)
            {
                match.Tick(new FrameInput(InputButtons.Heavy), new FrameInput(InputButtons.Special));
            }

            Assert.That(snapshot.P1InputHistory.Count, Is.EqualTo(6));
            Assert.That(snapshot.P1InputHistory.WasPressed(InputButtons.Light, 4), Is.True);
            Assert.That(snapshot.P1InputHistory.WasPressed(InputButtons.Heavy, 4), Is.False);
            Assert.That(snapshot.P2InputHistory.WasPressed(InputButtons.Medium, 4), Is.True);
            Assert.That(snapshot.P2InputHistory.WasPressed(InputButtons.Special, 4), Is.False);

            Assert.That(match.State.P1InputHistory.Count, Is.EqualTo(21));
            Assert.That(match.State.P1InputHistory.WasPressed(InputButtons.Light, 4), Is.False);
        }

        [Test]
        public void Deterministic600Ticks_FixedSeed12345_ProducesIdenticalFullState()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[600];
            FrameInput[] p2Inputs = new FrameInput[600];

            for (int i = 0; i < 600; i++)
            {
                p1Inputs[i] = NextRandomInput(rng);
                p2Inputs[i] = NextRandomInput(rng);
            }

            Match matchA = new Match();
            Match matchB = new Match();

            for (int i = 0; i < 600; i++)
            {
                matchA.Tick(p1Inputs[i], p2Inputs[i]);
                matchB.Tick(p1Inputs[i], p2Inputs[i]);
            }

            Assert.That(matchA.State.Tick, Is.EqualTo(matchB.State.Tick));
            TestMatchHelpers.AssertFightersEqual(matchA.State.P1, matchB.State.P1);
            TestMatchHelpers.AssertFightersEqual(matchA.State.P2, matchB.State.P2);

            for (int ago = 0; ago < MoveConfig.InputHistoryLength; ago++)
            {
                Assert.That(matchA.State.P1InputHistory.GetAgo(ago).Buttons, Is.EqualTo(matchB.State.P1InputHistory.GetAgo(ago).Buttons));
                Assert.That(matchA.State.P2InputHistory.GetAgo(ago).Buttons, Is.EqualTo(matchB.State.P2InputHistory.GetAgo(ago).Buttons));
            }
        }

    }
}
