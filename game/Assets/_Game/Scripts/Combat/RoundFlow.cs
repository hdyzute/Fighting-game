using System.Collections.Generic;

namespace GamePK.Combat
{
    internal static class RoundFlow
    {
        internal static void InitializeRound(
            MatchState state,
            MatchRules rules,
            int roundNumber,
            bool resetWins,
            int eventTick,
            List<CombatEvent> events)
        {
            state.RoundNumber = roundNumber;
            if (resetWins)
            {
                state.P1RoundWins = 0;
                state.P2RoundWins = 0;
                state.MatchWinner = MatchWinner.None;
            }

            state.P1 = new FighterState(MatchState.InitialPlayer1X, 0, true);
            state.P2 = new FighterState(MatchState.InitialPlayer2X, 0, false);
            state.HitstopTicks = 0;
            state.IsRoundOver = false;
            state.RoundWinner = MatchWinner.None;
            state.TimerTicks = rules.RoundTimeTicks;
            state.PhaseTick = 0;

            if (rules.IntroTicks > 0)
            {
                state.Phase = MatchPhase.Intro;
                events.Add(new CombatEvent(
                    CombatEventType.RoundStart,
                    0,
                    0,
                    AttackStrength.None,
                    0,
                    0,
                    eventTick,
                    roundNumber));
            }
            else
            {
                state.Phase = MatchPhase.Fighting;
            }
        }

        internal static void TickIntro(
            MatchState state,
            MatchRules rules,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            state.PhaseTick++;
            if (state.PhaseTick >= rules.IntroTicks)
            {
                state.Phase = MatchPhase.Fighting;
                state.PhaseTick = 0;

                // Không ăn phím tấn công bấm trước khi bắt đầu Fighting.
                FighterState p1 = state.P1;
                FighterState p2 = state.P2;
                p1.LastConsumedAttackTick = currentTick;
                p2.LastConsumedAttackTick = currentTick;
                state.P1 = p1;
                state.P2 = p2;

                events.Add(new CombatEvent(
                    CombatEventType.Fight,
                    0,
                    0,
                    AttackStrength.None,
                    0,
                    0,
                    eventTick,
                    state.RoundNumber));
            }
        }

        internal static void AdvanceFightingTimer(
            MatchState state,
            MatchRules rules,
            int eventTick,
            List<CombatEvent> events)
        {
            if (state.IsRoundOver)
            {
                FinishRound(state, state.RoundWinner, eventTick, events);
                return;
            }

            state.PhaseTick++;

            if (rules.RoundTimeTicks <= 0)
            {
                return;
            }

            if (state.TimerTicks > 0)
            {
                state.TimerTicks--;
            }

            if (state.TimerTicks <= 0)
            {
                state.TimerTicks = 0;
                state.HitstopTicks = 0;

                FighterState p1 = state.P1;
                FighterState p2 = state.P2;
                p1.VelX = 0;
                p1.VelY = 0;
                p2.VelX = 0;
                p2.VelY = 0;
                state.P1 = p1;
                state.P2 = p2;

                MatchWinner timeWinner;
                if (p1.Health > p2.Health)
                {
                    timeWinner = MatchWinner.Player1;
                }
                else if (p2.Health > p1.Health)
                {
                    timeWinner = MatchWinner.Player2;
                }
                else
                {
                    timeWinner = MatchWinner.None;
                }

                state.IsRoundOver = true;
                state.RoundWinner = timeWinner;

                events.Add(new CombatEvent(
                    CombatEventType.TimeOver,
                    0,
                    0,
                    AttackStrength.None,
                    0,
                    0,
                    eventTick,
                    state.RoundNumber));

                FinishRound(state, timeWinner, eventTick, events);
            }
        }

        internal static void FinishRound(
            MatchState state,
            MatchWinner roundWinner,
            int eventTick,
            List<CombatEvent> events)
        {
            int winnerPlayer;
            if (roundWinner == MatchWinner.Player1)
            {
                state.P1RoundWins++;
                winnerPlayer = 1;
            }
            else if (roundWinner == MatchWinner.Player2)
            {
                state.P2RoundWins++;
                winnerPlayer = 2;
            }
            else
            {
                state.P1RoundWins++;
                state.P2RoundWins++;
                winnerPlayer = 0;
            }

            state.Phase = MatchPhase.RoundEnd;
            state.PhaseTick = 0;

            events.Add(new CombatEvent(
                CombatEventType.RoundWon,
                winnerPlayer,
                0,
                AttackStrength.None,
                0,
                0,
                eventTick,
                state.RoundNumber));
        }

        internal static void TickRoundEnd(
            MatchState state,
            MatchRules rules,
            int eventTick,
            List<CombatEvent> events)
        {
            FighterState p1 = state.P1;
            FighterState p2 = state.P2;
            p1.WasHitInCurrentHitstop = false;
            p2.WasHitInCurrentHitstop = false;
            p1.WasBlockedInCurrentHitstop = false;
            p2.WasBlockedInCurrentHitstop = false;

            bool wasStillLaunching = p1.Action == FighterAction.KoLaunched || p2.Action == FighterAction.KoLaunched;

            AdvanceKoPostMatch(ref p1, 1, eventTick, events);
            AdvanceKoPostMatch(ref p2, 2, eventTick, events);

            state.P1 = p1;
            state.P2 = p2;

            // Chế độ Training (RoundEndTicks == 0): dừng hẳn sau K.O.
            if (rules.RoundEndTicks <= 0)
            {
                return;
            }

            // Đếm RoundEndTicks tính từ sau khi người thua chạm đất (hoặc ngay lúc hết giờ).
            if (wasStillLaunching)
            {
                return;
            }

            state.PhaseTick++;
            if (state.PhaseTick < rules.RoundEndTicks)
            {
                return;
            }

            bool p1Reached = state.P1RoundWins >= rules.RoundsToWin;
            bool p2Reached = state.P2RoundWins >= rules.RoundsToWin;

            if (p1Reached || p2Reached)
            {
                int winnerPlayer;
                if (p1Reached && p2Reached)
                {
                    state.MatchWinner = MatchWinner.None;
                    winnerPlayer = 0;
                }
                else if (p1Reached)
                {
                    state.MatchWinner = MatchWinner.Player1;
                    winnerPlayer = 1;
                }
                else
                {
                    state.MatchWinner = MatchWinner.Player2;
                    winnerPlayer = 2;
                }

                state.Phase = MatchPhase.MatchEnd;
                state.PhaseTick = 0;

                events.Add(new CombatEvent(
                    CombatEventType.MatchWon,
                    winnerPlayer,
                    0,
                    AttackStrength.None,
                    0,
                    0,
                    eventTick,
                    state.RoundNumber));
                return;
            }

            InitializeRound(state, rules, state.RoundNumber + 1, resetWins: false, eventTick: eventTick, events: events);
        }

        internal static void TickMatchEnd(
            MatchState state,
            MatchRules rules,
            int eventTick,
            List<CombatEvent> events)
        {
            if (state.PhaseTick >= rules.RematchDelayTicks && HasRematchButtonJustPressed(state))
            {
                InitializeRound(state, rules, 1, resetWins: true, eventTick: eventTick, events: events);
                return;
            }

            state.PhaseTick++;
        }

        internal static void AdvanceKoPostMatch(
            ref FighterState fighter,
            int playerNumber,
            int eventTick,
            List<CombatEvent> events)
        {
            if (fighter.Action != FighterAction.KoLaunched)
            {
                return;
            }

            fighter.ActionTick++;
            fighter.Y += fighter.VelY;
            fighter.VelY -= MoveConfig.Gravity;
            fighter.X = StageBounds.ClampToStage(fighter.X + fighter.VelX);

            if (fighter.Y <= 0)
            {
                fighter.Y = 0;
                fighter.VelX = 0;
                fighter.VelY = 0;
                fighter.Action = FighterAction.KnockedDown;
                fighter.ActionTick = 0;

                events.Add(new CombatEvent(
                    CombatEventType.Landed,
                    playerNumber,
                    0,
                    AttackStrength.None,
                    fighter.X,
                    0,
                    eventTick));
            }
        }

        private static bool HasRematchButtonJustPressed(MatchState state)
        {
            return IsRematchButtonPressed(state.P1InputHistory) ||
                   IsRematchButtonPressed(state.P2InputHistory);
        }

        private static bool IsRematchButtonPressed(InputHistory history)
        {
            return history.WasPressed(InputButtons.Light, 1) ||
                   history.WasPressed(InputButtons.Medium, 1) ||
                   history.WasPressed(InputButtons.Heavy, 1);
        }
    }
}
