using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class TickClockTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void Advance_OneSecondSplitAcrossSteps_Produces60TicksWithinTolerance(int steps)
        {
            TickClock clock = new TickClock();
            double dt = 1.0 / steps;
            int totalTicks = 0;

            for (int i = 0; i < steps; i++)
            {
                totalTicks += clock.Advance(dt);
            }

            Assert.That(totalTicks, Is.InRange(59, 61));
        }

        [Test]
        public void Advance_TwoSecondsInSingleCall_ClampsTo5TicksAndDiscardsExcess()
        {
            TickClock clock = new TickClock();

            int ticks = clock.Advance(2.0);
            int followUpTicks = clock.Advance(0.0);

            Assert.That(ticks, Is.EqualTo(5));
            Assert.That(followUpTicks, Is.EqualTo(0));
            Assert.That(clock.Remainder, Is.EqualTo(0.0));
        }

        [Test]
        public void Advance_NonPositiveDelta_ReturnsZeroTicks()
        {
            TickClock clock = new TickClock();

            Assert.That(clock.Advance(0.0), Is.EqualTo(0));
            Assert.That(clock.Advance(-0.5), Is.EqualTo(0));
            Assert.That(clock.Advance(double.NaN), Is.EqualTo(0));
            Assert.That(clock.Advance(double.PositiveInfinity), Is.EqualTo(0));
        }
    }
}
