using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class RoundAndMatchRulesTests
    {
        private static MoveSet CreateStandardMoveSet()
        {
            MoveData light = new MoveData(
                startup: 4, active: 3, recovery: 7,
                damage: 300, hitstun: 13, hitstop: 7, pushback: 400,
                hitbox: new Box(350, 1000, 500, 300),
                hitLevel: HitLevel.Mid, blockstun: 10, blockHitstop: 5, blockPushback: 500);

            MoveData medium = new MoveData(
                startup: 7, active: 3, recovery: 14,
                damage: 600, hitstun: 21, hitstop: 9, pushback: 600,
                hitbox: new Box(450, 800, 600, 400),
                hitLevel: HitLevel.Mid, blockstun: 14, blockHitstop: 7, blockPushback: 700);

            MoveData heavy = new MoveData(
                startup: 11, active: 4, recovery: 20,
                damage: 900, hitstun: 25, hitstop: 11, pushback: 900,
                hitbox: new Box(550, 900, 700, 400),
                hitLevel: HitLevel.Mid, blockstun: 17, blockHitstop: 9, blockPushback: 1000);

            return new MoveSet(light, medium, heavy);
        }

        private static Match CreateVersusMatch()
        {
            MoveSet moves = CreateStandardMoveSet();
            return new Match(moves, moves, MatchRules.Versus);
        }

        private static void AdvanceThroughIntro(Match match)
        {
            for (int i = 0; i < match.Rules.IntroTicks; i++)
            {
                match.Tick(default, default);
            }
        }

        private static bool HasEvent(Match match, CombatEventType type, out CombatEvent found)
        {
            for (int i = 0; i < match.Events.Count; i++)
            {
                if (match.Events[i].Type == type)
                {
                    found = match.Events[i];
                    return true;
                }
            }

            found = default;
            return false;
        }

        private static void SetupAndExecuteP1KoOnP2(Match match)
        {
            match.State.P1 = new FighterState(0, 0, true);
            FighterState p2 = new FighterState(700, 0, false);
            p2.Health = 300;
            match.State.P2 = p2;

            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, default);
            }
        }

        private static void AdvanceUntilKoLoserLands(Match match)
        {
            for (int i = 0; i < 160; i++)
            {
                match.Tick(default, default);
                if (HasEvent(match, CombatEventType.Landed, out _))
                {
                    return;
                }
            }

            Assert.Fail("Loser did not land after K.O.");
        }

        // Test 1
        [Test]
        public void VersusStart_Intro90TicksBlocksMovement_Tick90EntersFightingWithFightEvent_Tick91Moves()
        {
            Match match = CreateVersusMatch();

            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Intro));
            Assert.That(match.State.RoundNumber, Is.EqualTo(1));
            Assert.That(HasEvent(match, CombatEventType.RoundStart, out CombatEvent roundStart), Is.True);
            Assert.That(roundStart.RoundNumber, Is.EqualTo(1));

            int startX = match.State.P1.X;
            FrameInput holdForward = new FrameInput(InputButtons.Right);

            for (int tick = 1; tick <= 89; tick++)
            {
                match.Tick(holdForward, default);
                Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Intro), $"Tick {tick}");
                Assert.That(match.State.P1.X, Is.EqualTo(startX), $"Tick {tick}");
            }

            // Lần gọi thứ 90: chuyển sang Fighting, phát Fight, vẫn chưa dịch chuyển.
            match.Tick(holdForward, default);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Fighting));
            Assert.That(HasEvent(match, CombatEventType.Fight, out _), Is.True);
            Assert.That(match.State.P1.X, Is.EqualTo(startX));

            // Lần gọi thứ 91: đã xử lý input và di chuyển.
            match.Tick(holdForward, default);
            Assert.That(match.State.P1.X, Is.GreaterThan(startX));
        }

        // Test 2
        [Test]
        public void Timer_StartsAt5940_DecrementsBy1EachFightingTick_FreezesDuring7TickHitstop()
        {
            Match match = CreateVersusMatch();
            Assert.That(match.State.TimerTicks, Is.EqualTo(5940));

            AdvanceThroughIntro(match);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Fighting));
            Assert.That(match.State.TimerTicks, Is.EqualTo(5940));

            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            // Tick 1..4 của Fighting: Light chạm ở tick 4 -> hitstop 7 tick.
            match.Tick(new FrameInput(InputButtons.Light), default);
            Assert.That(match.State.TimerTicks, Is.EqualTo(5939));

            match.Tick(default, default);
            Assert.That(match.State.TimerTicks, Is.EqualTo(5938));

            match.Tick(default, default);
            Assert.That(match.State.TimerTicks, Is.EqualTo(5937));

            match.Tick(default, default);
            Assert.That(match.State.TimerTicks, Is.EqualTo(5936));
            Assert.That(match.State.HitstopTicks, Is.EqualTo(7));

            // 7 tick hitstop: đồng hồ không giảm.
            for (int i = 1; i <= 7; i++)
            {
                match.Tick(default, default);
                Assert.That(match.State.TimerTicks, Is.EqualTo(5936), $"Hitstop tick {i}");
            }

            // Hết hitstop: đồng hồ lại giảm 1.
            match.Tick(default, default);
            Assert.That(match.State.TimerTicks, Is.EqualTo(5935));
        }

        // Test 3
        [Test]
        public void TimeOver_Player1HasMoreHealth_EmitsTimeOverAndRoundWonForP1_IncrementsP1RoundWins()
        {
            Match match = CreateVersusMatch();
            AdvanceThroughIntro(match);

            FighterState p2 = match.State.P2;
            p2.Health = 7000;
            match.State.P2 = p2;
            match.State.TimerTicks = 2;

            match.Tick(default, default);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Fighting));
            Assert.That(match.State.TimerTicks, Is.EqualTo(1));

            match.Tick(default, default);
            Assert.That(match.State.TimerTicks, Is.EqualTo(0));
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.RoundEnd));
            Assert.That(match.State.IsRoundOver, Is.True);
            Assert.That(match.State.RoundWinner, Is.EqualTo(MatchWinner.Player1));
            Assert.That(match.State.P1RoundWins, Is.EqualTo(1));
            Assert.That(match.State.P2RoundWins, Is.EqualTo(0));

            Assert.That(HasEvent(match, CombatEventType.TimeOver, out _), Is.True);
            Assert.That(HasEvent(match, CombatEventType.RoundWon, out CombatEvent roundWon), Is.True);
            Assert.That(roundWon.Player, Is.EqualTo(1));
        }

        // Test 4
        [Test]
        public void TimeOver_EqualHealth_AwardsOneRoundWinToBothPlayers()
        {
            Match match = CreateVersusMatch();
            AdvanceThroughIntro(match);

            match.State.TimerTicks = 1;
            match.Tick(default, default);

            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.RoundEnd));
            Assert.That(match.State.RoundWinner, Is.EqualTo(MatchWinner.None));
            Assert.That(match.State.P1RoundWins, Is.EqualTo(1));
            Assert.That(match.State.P2RoundWins, Is.EqualTo(1));

            Assert.That(HasEvent(match, CombatEventType.TimeOver, out _), Is.True);
            Assert.That(HasEvent(match, CombatEventType.RoundWon, out CombatEvent roundWon), Is.True);
            Assert.That(roundWon.Player, Is.EqualTo(0));
        }

        // Test 5
        [Test]
        public void KOInRound1_AwardsWin_After120TicksPostLandingTransitionsToRound2IntroWithResetState()
        {
            Match match = CreateVersusMatch();
            AdvanceThroughIntro(match);

            SetupAndExecuteP1KoOnP2(match);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.RoundEnd));
            Assert.That(match.State.P1RoundWins, Is.EqualTo(1));
            Assert.That(match.State.P2RoundWins, Is.EqualTo(0));

            AdvanceUntilKoLoserLands(match);
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.RoundEnd));

            // 119 tick sau khi chạm đất: vẫn đang RoundEnd.
            for (int i = 1; i <= 119; i++)
            {
                match.Tick(default, default);
                Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.RoundEnd), $"Post-landing tick {i}");
            }

            // Đúng tick thứ 120 sau khi chạm đất: sang hiệp 2, vào Intro.
            match.Tick(default, default);
            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.Intro));
            Assert.That(match.State.RoundNumber, Is.EqualTo(2));
            Assert.That(match.State.P1.X, Is.EqualTo(MatchState.InitialPlayer1X));
            Assert.That(match.State.P2.X, Is.EqualTo(MatchState.InitialPlayer2X));
            Assert.That(match.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.TimerTicks, Is.EqualTo(5940));
            Assert.That(match.State.P1RoundWins, Is.EqualTo(1));
            Assert.That(match.State.P2RoundWins, Is.EqualTo(0));
            Assert.That(HasEvent(match, CombatEventType.RoundStart, out CombatEvent rs), Is.True);
            Assert.That(rs.RoundNumber, Is.EqualTo(2));
        }

        // Test 6
        [Test]
        public void WinningTwoRounds_TransitionsToMatchEndWithMatchWinnerAndMatchWonEvent()
        {
            Match match = CreateVersusMatch();

            // Hiệp 1: P1 thắng bằng hết giờ.
            AdvanceThroughIntro(match);
            FighterState p2 = match.State.P2;
            p2.Health = 5000;
            match.State.P2 = p2;
            match.State.TimerTicks = 1;
            match.Tick(default, default);
            for (int i = 0; i < 120; i++) match.Tick(default, default);

            Assert.That(match.State.RoundNumber, Is.EqualTo(2));
            Assert.That(match.State.P1RoundWins, Is.EqualTo(1));

            // Hiệp 2: P1 thắng tiếp.
            AdvanceThroughIntro(match);
            p2 = match.State.P2;
            p2.Health = 4000;
            match.State.P2 = p2;
            match.State.TimerTicks = 1;
            match.Tick(default, default);
            Assert.That(match.State.P1RoundWins, Is.EqualTo(2));

            for (int i = 0; i < 120; i++) match.Tick(default, default);

            Assert.That(match.State.Phase, Is.EqualTo(MatchPhase.MatchEnd));
            Assert.That(match.State.MatchWinner, Is.EqualTo(MatchWinner.Player1));
            Assert.That(HasEvent(match, CombatEventType.MatchWon, out CombatEvent matchWon), Is.True);
            Assert.That(matchWon.Player, Is.EqualTo(1));
        }

        // Test 7
        [Test]
        public void Rematch_LightPressedBefore60TicksDoesNothing_After60TicksResetsToRound1ZeroZeroIntro()
        {
            Match match = CreateVersusMatch();
            AdvanceThroughIntro(match);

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
            AdvanceThroughIntro(match);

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
            AdvanceThroughIntro(match);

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
            AdvanceThroughIntro(match);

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
            AdvanceThroughIntro(match);
            FighterState p2 = match.State.P2;
            p2.Health = 8000;
            match.State.P2 = p2;
            match.State.TimerTicks = 1;
            match.Tick(default, default);
            for (int i = 0; i < 120; i++) match.Tick(default, default);

            // Vào giữa hiệp 2 (Fighting).
            AdvanceThroughIntro(match);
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
            AssertFightersEqual(matchA.State.P1, matchB.State.P1);
            AssertFightersEqual(matchA.State.P2, matchB.State.P2);
        }

        private static FrameInput NextRandomInput(Random rng)
        {
            InputButtons buttons = InputButtons.None;

            int horiz = rng.Next(4);
            if (horiz == 1) buttons |= InputButtons.Left;
            else if (horiz == 2) buttons |= InputButtons.Right;
            else if (horiz == 3) buttons |= InputButtons.Left | InputButtons.Right;

            int vert = rng.Next(6);
            if (vert == 1) buttons |= InputButtons.Up;
            else if (vert == 2) buttons |= InputButtons.Down;

            int atk = rng.Next(7);
            if (atk == 1) buttons |= InputButtons.Light;
            else if (atk == 2) buttons |= InputButtons.Medium;
            else if (atk == 3) buttons |= InputButtons.Heavy;

            return new FrameInput(buttons);
        }

        private static void AssertFightersEqual(FighterState a, FighterState b)
        {
            Assert.That(a.X, Is.EqualTo(b.X));
            Assert.That(a.Y, Is.EqualTo(b.Y));
            Assert.That(a.FacingRight, Is.EqualTo(b.FacingRight));
            Assert.That(a.Action, Is.EqualTo(b.Action));
            Assert.That(a.ActionTick, Is.EqualTo(b.ActionTick));
            Assert.That(a.VelX, Is.EqualTo(b.VelX));
            Assert.That(a.VelY, Is.EqualTo(b.VelY));
            Assert.That(a.Health, Is.EqualTo(b.Health));
            Assert.That(a.IsCrouchBlocking, Is.EqualTo(b.IsCrouchBlocking));
        }
    }
}
