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

            int savedP1Meter = resetWins ? 0 : state.P1.Meter;
            int savedP2Meter = resetWins ? 0 : state.P2.Meter;
            FighterState p1 = new FighterState(MatchState.InitialPlayer1X, 0, true);
            FighterState p2 = new FighterState(MatchState.InitialPlayer2X, 0, false);
            p1.Meter = savedP1Meter;
            p2.Meter = savedP2Meter;
            state.P1 = p1;
            state.P2 = p2;
            state.HitstopTicks = 0;
            state.SuperFreezeTicks = 0;
            state.SuperFreezeCaster = 0;
            state.P1Projectile = default;
            state.P2Projectile = default;
            state.IsRoundOver = false;
            state.RoundWinner = MatchWinner.None;
            state.TimerTicks = rules.RoundTimeTicks;
            state.PhaseTick = 0;
            state.TrainingFreeTicks = 0;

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

        internal static void AdvanceRoundEnd(
            MatchState state,
            MatchRules rules,
            bool wasStillLaunching,
            int eventTick,
            List<CombatEvent> events)
        {
            // Đếm tính từ sau khi người thua chạm đất (hoặc ngay lúc hết giờ).
            if (wasStillLaunching)
            {
                return;
            }

            // Chế độ Training: sau khi người thua nằm xuống 60 tick thì đấu lại từ đầu với đủ máu.
            if (rules.IsTraining)
            {
                state.PhaseTick++;
                if (state.PhaseTick >= CombatConfig.TrainingKoResetTicks)
                {
                    InitializeRound(state, rules, 1, resetWins: true, eventTick: eventTick, events: events);
                }

                return;
            }

            if (rules.RoundEndTicks <= 0)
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

        internal static bool TickMatchEnd(
            MatchState state,
            MatchRules rules,
            int eventTick,
            List<CombatEvent> events)
        {
            if (state.PhaseTick >= rules.RematchDelayTicks && HasRematchButtonJustPressed(state))
            {
                InitializeRound(state, rules, 1, resetWins: true, eventTick: eventTick, events: events);
                return true;
            }

            state.PhaseTick++;
            return false;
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

        internal static bool AreBothFreeForTrainingRegen(MatchState state)
        {
            return IsFreeForTrainingRegen(state.P1.Action) && IsFreeForTrainingRegen(state.P2.Action);
        }

        internal static void AdvanceTrainingHealthRegen(MatchState state, MatchRules rules, bool bothFreeBefore)
        {
            if (!rules.IsTraining || state.Phase != MatchPhase.Fighting || state.IsRoundOver)
            {
                state.TrainingFreeTicks = 0;
                return;
            }

            bool needsRecover = state.P1.Health < CombatConfig.MaxHealth ||
                                state.P2.Health < CombatConfig.MaxHealth ||
                                state.P1.Meter < CombatConfig.MaxMeter ||
                                state.P2.Meter < CombatConfig.MaxMeter;
            if (!needsRecover || !bothFreeBefore || !AreBothFreeForTrainingRegen(state))
            {
                state.TrainingFreeTicks = 0;
                return;
            }

            state.TrainingFreeTicks++;
            if (state.TrainingFreeTicks >= CombatConfig.TrainingRegenFreeTicks)
            {
                FighterState p1 = state.P1;
                FighterState p2 = state.P2;
                p1.Health = CombatConfig.MaxHealth;
                p2.Health = CombatConfig.MaxHealth;
                p1.Meter = CombatConfig.MaxMeter;
                p2.Meter = CombatConfig.MaxMeter;
                state.P1 = p1;
                state.P2 = p2;
                state.TrainingFreeTicks = 0;
            }
        }

        private static bool IsFreeForTrainingRegen(FighterAction action)
        {
            return action != FighterAction.Hitstun &&
                   action != FighterAction.AirHitstun &&
                   action != FighterAction.Blockstun &&
                   action != FighterAction.KnockedDown &&
                   action != FighterAction.Thrown &&
                   action != FighterAction.Throwing &&
                   action != FighterAction.KoLaunched;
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
