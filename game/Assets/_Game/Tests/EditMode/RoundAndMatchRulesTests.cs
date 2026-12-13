using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class RoundAndMatchRulesTests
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

            TestMatchHelpers.AdvanceThroughIntro(match);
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
            TestMatchHelpers.AdvanceThroughIntro(match);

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
            TestMatchHelpers.AdvanceThroughIntro(match);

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
            TestMatchHelpers.AdvanceThroughIntro(match);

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
            TestMatchHelpers.AdvanceThroughIntro(match);
            FighterState p2 = match.State.P2;
            p2.Health = 5000;
            match.State.P2 = p2;
            match.State.TimerTicks = 1;
            match.Tick(default, default);
            for (int i = 0; i < 120; i++) match.Tick(default, default);

            Assert.That(match.State.RoundNumber, Is.EqualTo(2));
            Assert.That(match.State.P1RoundWins, Is.EqualTo(1));

            // Hiệp 2: P1 thắng tiếp.
            TestMatchHelpers.AdvanceThroughIntro(match);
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

    }
}
