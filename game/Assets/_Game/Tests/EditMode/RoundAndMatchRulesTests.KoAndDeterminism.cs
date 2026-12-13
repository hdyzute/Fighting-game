using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class RoundAndMatchRulesTests
    {

        // Test 7
        [Test]
        public void Rematch_LightPressedBefore60TicksDoesNothing_After60TicksResetsToRound1ZeroZeroIntro()
        {
            Match match = CreateVersusMatch();
            TestMatchHelpers.AdvanceThroughIntro(match);

            // Cho P1 có sẵn 1 hiệp thắng rồi thắng thêm hiệp 2.
            match.State.P1RoundWins = 1;
            FighterState p2 = match.State.P2;
            p2.Health = 5000;
            match.State.P2 = p2;
            match.State.TimerTicks = 1;
            match.Tick(default, default);
            for (int i = 0; i < 120; i++) match.Tick(default, default);

            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.MatchEnd));

            // Bấm Nhẹ ở tick 30 (trước 60 tick): không có gì xảy ra.
            for (int i = 1; i <= 29; i++) match.Tick(default, default);
            match.Tick(new FrameInput(InputButtons.Light), default);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.MatchEnd));

            // Bấm Nhẹ ở tick 60 (chưa đủ sau 60 tick): vẫn không có gì.
            for (int i = 31; i <= 59; i++) match.Tick(default, default);
            match.Tick(new FrameInput(InputButtons.Light), default);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.MatchEnd));

            // Thả ra 1 tick rồi bấm Nhẹ sau 60 tick: bắt đầu trận mới hiệp 1, 0-0, Intro.
            match.Tick(default, default);
            match.Tick(new FrameInput(InputButtons.Light), default);

            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Intro));
            Assert.That(match.State.RoundNumber, Is.EqualTo(1));
            Assert.That(match.State.P1RoundWins, Is.EqualTo(0));
            Assert.That(match.State.P2RoundWins, Is.EqualTo(0));
            Assert.That(match.State.MatchWinner, Is.EqualTo(MatchWinner.None));
            Assert.That(HasEvent(match, CombatEventType.RoundStart, out CombatEvent rs), Is.True);
            Assert.That(rs.RoundNumber, Is.EqualTo(1));
        }

        // Test 8
        [Test]
        public void DoubleKO_BothPlayersTradeLethalBlows_BothGainOneRoundWin()
        {
            Match match = CreateVersusMatch();
            TestMatchHelpers.AdvanceThroughIntro(match);

            FighterState p1 = new FighterState(0, 0, true);
            FighterState p2 = new FighterState(700, 0, false);
            p1.Health = 300;
            p2.Health = 300;
            match.State.P1 = p1;
            match.State.P2 = p2;

            FrameInput light = new FrameInput(InputButtons.Light);
            match.Tick(light, light);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Health, Is.EqualTo(0));
            Assert.That(match.State.P2.Health, Is.EqualTo(0));
            Assert.That(match.State.RoundWinner, Is.EqualTo(MatchWinner.None));
            Assert.That(match.State.P1RoundWins, Is.EqualTo(1));
            Assert.That(match.State.P2RoundWins, Is.EqualTo(1));
            Assert.That(HasEvent(match, CombatEventType.KO, out CombatEvent ko), Is.True);
            Assert.That(ko.Player, Is.EqualTo(0));
            Assert.That(HasEvent(match, CombatEventType.RoundWon, out CombatEvent rw), Is.True);
            Assert.That(rw.Player, Is.EqualTo(0));
        }

        // Test 9
        [Test]
        public void BothReachTwoRoundWinsSimultaneously_MatchEndWithDrawMatchWinnerNone()
        {
            Match match = CreateVersusMatch();
            TestMatchHelpers.AdvanceThroughIntro(match);

            match.State.P1RoundWins = 1;
            match.State.P2RoundWins = 1;
            match.State.TimerTicks = 1;

            // Hết giờ bằng máu ở tỉ số 1-1 -> cả hai lên 2.
            match.Tick(default, default);
            Assert.That(match.State.P1RoundWins, Is.EqualTo(2));
            Assert.That(match.State.P2RoundWins, Is.EqualTo(2));

            for (int i = 0; i < 120; i++) match.Tick(default, default);

            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.MatchEnd));
            Assert.That(match.State.MatchWinner, Is.EqualTo(MatchWinner.None));
            Assert.That(HasEvent(match, CombatEventType.MatchWon, out CombatEvent matchWon), Is.True);
            Assert.That(matchWon.Player, Is.EqualTo(0));
        }

        // Test 10
        [Test]
        public void InRoundEndAndMatchEnd_HoldingMovementInput_WinnerDoesNotMove()
        {
            Match match = CreateVersusMatch();
            TestMatchHelpers.AdvanceThroughIntro(match);

            // Đưa P1 thắng 2-0 bằng K.O. ở hiệp quyết định.
            match.State.P1RoundWins = 1;
            SetupAndExecuteP1KoOnP2(match);

            int p1X = match.State.P1.X;
            FrameInput holdMove = new FrameInput(InputButtons.Right);

            // Trong suốt hitstop + bay K.O. + 120 tick RoundEnd -> sang MatchEnd: P1 không hề dịch chuyển.
            bool reachedMatchEnd = false;
            for (int i = 0; i < 250; i++)
            {
                match.Tick(holdMove, holdMove);
                Assert.That(match.State.P1.X, Is.EqualTo(p1X), $"RoundEnd tick {i}");
                if (match.State.Phase == MatchPhase.MatchEnd)
                {
                    reachedMatchEnd = true;
                    break;
                }
            }

            Assert.That(reachedMatchEnd, Is.True);

            // Trong MatchEnd: giữ phím đi tiếp 100 tick vẫn đứng yên.
            for (int i = 0; i < 100; i++)
            {
                match.Tick(holdMove, holdMove);
                Assert.That(match.State.P1.X, Is.EqualTo(p1X), $"MatchEnd tick {i}");
            }
        }

        // Test 11
        [Test]
        public void TrainingMode_NoIntro_TimerUnchangedAfter1000Ticks_KORestartsAfter60TicksOnGround()
        {
            MoveSet moves = CreateStandardMoveSet();
            Match match = new Match(moves, moves);

            Assert.That(match.Rules, Is.SameAs(MatchRules.Training));
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Fighting));
            Assert.That(match.State.TimerTicks, Is.EqualTo(0));
            Assert.That(match.Events.Count, Is.EqualTo(0));

            for (int i = 0; i < 1000; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.TimerTicks, Is.EqualTo(0));
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Fighting));

            // K.O. trong Training: sau khi người thua chạm đất nằm 60 tick sẽ đấu lại từ đầu (không sang hiệp 2 hay MatchEnd).
            SetupAndExecuteP1KoOnP2(match);
            Assert.That(match.State.IsRoundOver, Is.True);
            Assert.That(match.State.RoundWinner, Is.EqualTo(MatchWinner.Player1));

            AdvanceUntilKoLoserLands(match);
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));

            for (int i = 1; i <= 59; i++)
            {
                match.Tick(default, default);
                Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.RoundEnd), $"Post-landing tick {i}");
            }

            match.Tick(default, default);
            Assert.That(match.State.RoundNumber, Is.EqualTo(1));
            Assert.That(match.State.IsRoundOver, Is.False);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Fighting));
            Assert.That(match.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P1.X, Is.EqualTo(MatchState.InitialPlayer1X));
            Assert.That(match.State.P2.X, Is.EqualTo(MatchState.InitialPlayer2X));
        }

        // Test 12
        [Test]
        public void Clone_MidRound2_PreservesPhaseRoundNumberWinsAndTimerWhileOriginalAdvances()
        {
            Match match = CreateVersusMatch();

            // Kết thúc hiệp 1 (P1 thắng).
            TestMatchHelpers.AdvanceThroughIntro(match);
            FighterState p2 = match.State.P2;
            p2.Health = 8000;
            match.State.P2 = p2;
            match.State.TimerTicks = 1;
            match.Tick(default, default);
            for (int i = 0; i < 120; i++) match.Tick(default, default);

            // Vào giữa hiệp 2 (Fighting).
            TestMatchHelpers.AdvanceThroughIntro(match);
            for (int i = 0; i < 25; i++)
            {
                match.Tick(new FrameInput(InputButtons.Right), default);
            }

            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Fighting));
            Assert.That(match.State.RoundNumber, Is.EqualTo(2));
            Assert.That(match.State.P1RoundWins, Is.EqualTo(1));
            Assert.That(match.State.P2RoundWins, Is.EqualTo(0));
            int savedTimer = match.State.TimerTicks;
            int savedPhaseTick = match.State.PhaseTick;

            MatchState snapshot = match.State.Clone();

            // Chạy tiếp bản gốc đến hết hiệp 2 -> MatchEnd.
            match.State.TimerTicks = 2;
            for (int i = 0; i < 150; i++)
            {
                match.Tick(new FrameInput(InputButtons.Left), default);
            }

            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.MatchEnd));

            // Bản sao vẫn nguyên vẹn giá trị giữa hiệp 2.
            Assert.That(snapshot.Phase, Is.EqualTo(MatchPhase.Fighting));
            Assert.That(snapshot.RoundNumber, Is.EqualTo(2));
            Assert.That(snapshot.P1RoundWins, Is.EqualTo(1));
            Assert.That(snapshot.P2RoundWins, Is.EqualTo(0));
            Assert.That(snapshot.TimerTicks, Is.EqualTo(savedTimer));
            Assert.That(snapshot.PhaseTick, Is.EqualTo(savedPhaseTick));
            Assert.That(snapshot.IsRoundOver, Is.False);
            Assert.That(snapshot.MatchWinner, Is.EqualTo(MatchWinner.None));
        }

        // Test 13
        [Test]
        public void Deterministic3000TicksVersus_Seed12345_ProducesIdenticalFullStateAndEventsEveryTick()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[3000];
            FrameInput[] p2Inputs = new FrameInput[3000];

            for (int i = 0; i < 3000; i++)
            {
                p1Inputs[i] = NextRandomInput(rng);
                p2Inputs[i] = NextRandomInput(rng);
            }

            Match matchA = CreateVersusMatch();
            Match matchB = CreateVersusMatch();

            // Kiểm tra sự kiện khởi tạo (RoundStart hiệp 1).
            Assert.That(matchA.Events.Count, Is.EqualTo(matchB.Events.Count));
            for (int e = 0; e < matchA.Events.Count; e++)
            {
                Assert.That(matchA.Events[e], Is.EqualTo(matchB.Events[e]));
            }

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

            Assert.That(matchA.State.Tick, Is.EqualTo(matchB.State.Tick));
            Assert.That(matchA.State.Phase, Is.EqualTo(matchB.State.Phase));
            Assert.That(matchA.State.PhaseTick, Is.EqualTo(matchB.State.PhaseTick));
            Assert.That(matchA.State.RoundNumber, Is.EqualTo(matchB.State.RoundNumber));
            Assert.That(matchA.State.P1RoundWins, Is.EqualTo(matchB.State.P1RoundWins));
            Assert.That(matchA.State.P2RoundWins, Is.EqualTo(matchB.State.P2RoundWins));
            Assert.That(matchA.State.TimerTicks, Is.EqualTo(matchB.State.TimerTicks));
            Assert.That(matchA.State.HitstopTicks, Is.EqualTo(matchB.State.HitstopTicks));
            Assert.That(matchA.State.IsRoundOver, Is.EqualTo(matchB.State.IsRoundOver));
            Assert.That(matchA.State.RoundWinner, Is.EqualTo(matchB.State.RoundWinner));
            Assert.That(matchA.State.MatchWinner, Is.EqualTo(matchB.State.MatchWinner));
            TestMatchHelpers.AssertFightersEqual(matchA.State.P1, matchB.State.P1);
            TestMatchHelpers.AssertFightersEqual(matchA.State.P2, matchB.State.P2);
        }

    }
}
