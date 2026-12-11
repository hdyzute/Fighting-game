using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class MatchTests
    {
        [Test]
        public void MatchState_InitialValues_HasExpectedFighterPositionsAndZeroTick()
        {
            MatchState state = new MatchState();

            Assert.That(state.Tick, Is.EqualTo(0));
            Assert.That(state.P1.X, Is.EqualTo(-2000));
            Assert.That(state.P1.Y, Is.EqualTo(0));
            Assert.That(state.P1.FacingRight, Is.True);
            Assert.That(state.P2.X, Is.EqualTo(2000));
            Assert.That(state.P2.Y, Is.EqualTo(0));
            Assert.That(state.P2.FacingRight, Is.False);
        }

        [Test]
        public void Match_TickTenTimes_IncrementsTickToTen()
        {
            Match match = new Match();

            for (int i = 0; i < 10; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.Tick, Is.EqualTo(10));
        }
    }
}
