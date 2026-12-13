using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class JumpCrouchAndInputHistoryTests
    {

        private static FrameInput NextRandomInput(Random rng)
        {
            InputButtons buttons = InputButtons.None;
            int horiz = rng.Next(4); // 0: none, 1: left, 2: right, 3: both
            if (horiz == 1) buttons |= InputButtons.Left;
            else if (horiz == 2) buttons |= InputButtons.Right;
            else if (horiz == 3) buttons |= InputButtons.Left | InputButtons.Right;

            int vert = rng.Next(6); // ít nhảy hơn để có đủ đi bộ, ngồi, nhảy
            if (vert == 1) buttons |= InputButtons.Up;
            else if (vert == 2 || vert == 3) buttons |= InputButtons.Down;
            else if (vert == 4) buttons |= InputButtons.Up | InputButtons.Down;

            if (rng.Next(4) == 0) buttons |= InputButtons.Light;
            if (rng.Next(6) == 0) buttons |= InputButtons.Medium;
            if (rng.Next(8) == 0) buttons |= InputButtons.Heavy;
            if (rng.Next(10) == 0) buttons |= InputButtons.Special;
            if (rng.Next(16) == 0) buttons |= InputButtons.Super;

            return new FrameInput(buttons);
        }

        [Test]
        public void HoldUpFromStanding_FourTicksJumpSquatAtY0_FifthTickAirborneAtY160()
        {
            Match match = new Match();
            FrameInput up = new FrameInput(InputButtons.Up);

            for (int i = 1; i <= 4; i++)
            {
                match.Tick(up, default);
                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.JumpSquat));
                Assert.That(match.State.P1.ActionTick, Is.EqualTo(i));
                Assert.That(match.State.P1.Y, Is.EqualTo(0));
            }

            match.Tick(up, default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Airborne));
            Assert.That(match.State.P1.ActionTick, Is.EqualTo(1));
            Assert.That(match.State.P1.Y, Is.EqualTo(160));
        }

        [Test]
        public void NeutralJump_PeakIs1680_LandsAfterExactly41AirborneTicks_XUnchanged()
        {
            Match match = new Match();
            int startX = match.State.P1.X;

            // Tick 1 bấm Lên, sau đó thả.
            match.Tick(new FrameInput(InputButtons.Up), default);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.JumpSquat));
            Assert.That(match.State.P1.Y, Is.EqualTo(0));

            int maxY = 0;
            int airborneTicks = 0;
            while (airborneTicks < 100)
            {
                match.Tick(default, default);
                airborneTicks++;

                Assert.That(match.State.P1.X, Is.EqualTo(startX));
                if (match.State.P1.Y > maxY)
                {
                    maxY = match.State.P1.Y;
                }

                if (match.State.P1.Y == 0)
                {
                    break;
                }
            }

            Assert.That(maxY, Is.EqualTo(1680));
            Assert.That(airborneTicks, Is.EqualTo(41));
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Landing));
        }

        [Test]
        public void ForwardJump_IncreasesXBy1845FromTakeoffToLanding()
        {
            Match match = new Match();
            match.Tick(new FrameInput(InputButtons.Up | InputButtons.Right), default);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, default);
            }

            int takeoffX = match.State.P1.X;
            for (int i = 0; i < 41; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Y, Is.EqualTo(0));
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Landing));
            Assert.That(match.State.P1.X - takeoffX, Is.EqualTo(1845));
        }

        [Test]
        public void BackwardJump_DecreasesXBy1640FromTakeoffToLanding()
        {
            Match match = new Match();
            match.Tick(new FrameInput(InputButtons.Up | InputButtons.Left), default);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, default);
            }

            int takeoffX = match.State.P1.X;
            for (int i = 0; i < 41; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Y, Is.EqualTo(0));
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Landing));
            Assert.That(takeoffX - match.State.P1.X, Is.EqualTo(1640));
        }

        [Test]
        public void ChangeDirectionMidAir_DoesNotChangeVelX()
        {
            Match match = new Match();
            match.Tick(new FrameInput(InputButtons.Up | InputButtons.Right), default);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, default);
            }

            FrameInput[] airInputs =
            {
                new FrameInput(InputButtons.Left),
                new FrameInput(InputButtons.Right),
                new FrameInput(InputButtons.Down | InputButtons.Left),
                new FrameInput(InputButtons.None)
            };

            for (int i = 0; i < 25; i++)
            {
                match.Tick(airInputs[i % airInputs.Length], default);
                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Airborne));
                Assert.That(match.State.P1.VelX, Is.EqualTo(MoveConfig.JumpForwardSpeed));
            }
        }

        [Test]
        public void AfterLanding_ThreeTicksCannotWalk_NextTickCanWalk()
        {
            Match match = new Match();
            match.Tick(new FrameInput(InputButtons.Up), default);
            for (int i = 0; i < 3 + 41; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Landing));
            Assert.That(match.State.P1.Y, Is.EqualTo(0));
            int landedX = match.State.P1.X;

            FrameInput forward = new FrameInput(InputButtons.Right);
            for (int i = 1; i <= 3; i++)
            {
                match.Tick(forward, default);
                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Landing));
                Assert.That(match.State.P1.ActionTick, Is.EqualTo(i));
                Assert.That(match.State.P1.X, Is.EqualTo(landedX));
            }

            match.Tick(forward, default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(match.State.P1.X, Is.EqualTo(landedX + MoveConfig.WalkForwardSpeed));
        }

        [Test]
        public void HoldUpContinuously_JumpsLandsStuns3TicksThenJumpsAgain()
        {
            Match match = new Match();
            FrameInput up = new FrameInput(InputButtons.Up);

            // 4 tick JumpSquat + 41 tick Airborne (chạm đất ở tick 45).
            for (int i = 0; i < 4 + 41; i++)
            {
                match.Tick(up, default);
            }

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Landing));
            Assert.That(match.State.P1.Y, Is.EqualTo(0));

            // 3 tick khựng Landing.
            for (int i = 1; i <= 3; i++)
            {
                match.Tick(up, default);
                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Landing));
                Assert.That(match.State.P1.ActionTick, Is.EqualTo(i));
                Assert.That(match.State.P1.Y, Is.EqualTo(0));
            }

            // 4 tick JumpSquat cho cú nhảy thứ hai.
            for (int i = 1; i <= 4; i++)
            {
                match.Tick(up, default);
                Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.JumpSquat));
                Assert.That(match.State.P1.ActionTick, Is.EqualTo(i));
                Assert.That(match.State.P1.Y, Is.EqualTo(0));
            }

            // Tick tiếp theo rời đất lần 2.
            match.Tick(up, default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Airborne));
            Assert.That(match.State.P1.Y, Is.EqualTo(160));
        }

    }
}
