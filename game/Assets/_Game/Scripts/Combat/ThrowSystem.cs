using System;
using System.Collections.Generic;

namespace GamePK.Combat
{
    public static class ThrowSystem
    {
        public static bool IsInThrowAnimation(FighterState fighter)
        {
            return fighter.Action == FighterAction.Throwing || fighter.Action == FighterAction.Thrown;
        }

        internal static bool TryStartThrow(
            ref FighterState fighter,
            InputHistory history,
            int currentTick)
        {
            if (history == null)
            {
                return false;
            }

            int lightPress = history.FindLatestPressTick(InputButtons.Light, MoveConfig.InputBufferTicks, currentTick);
            int medPress = history.FindLatestPressTick(InputButtons.Medium, MoveConfig.InputBufferTicks, currentTick);

            if (lightPress <= fighter.LastConsumedAttackTick || medPress <= fighter.LastConsumedAttackTick)
            {
                return false;
            }

            if (Math.Abs(lightPress - medPress) > 1)
            {
                return false;
            }

            StartThrowAttempt(ref fighter, Math.Max(lightPress, medPress));
            return true;
        }

        internal static bool TryPlinkReplaceWithThrow(
            ref FighterState fighter,
            InputHistory history,
            int currentTick)
        {
            // Nới 1 tick: tick trước đã ra Nhẹ hoặc Vừa trên đất (không phải từ chain cancel) và mới ở tick đầu tiên.
            if (history == null ||
                fighter.Action != FighterAction.Attacking ||
                fighter.CurrentMoveKind != MoveKind.Normal ||
                fighter.ActionTick != 1 ||
                fighter.CurrentAttackStance == AttackStance.Airborne ||
                fighter.HasHitCurrentMove ||
                fighter.StartedViaChainCancel ||
                fighter.LastConsumedAttackTick != currentTick - 1)
            {
                return false;
            }

            bool isLight = fighter.CurrentMoveStrength == AttackStrength.Light;
            bool isMedium = fighter.CurrentMoveStrength == AttackStrength.Medium;
            if (!isLight && !isMedium)
            {
                return false;
            }

            InputButtons secondButton = isLight ? InputButtons.Medium : InputButtons.Light;
            int secondPress = history.FindLatestPressTick(secondButton, 1, currentTick);
            if (secondPress != currentTick)
            {
                return false;
            }

            StartThrowAttempt(ref fighter, currentTick);
            return true;
        }

        internal static bool AdvanceThrowAttempt(ref FighterState fighter)
        {
            if (fighter.ActionTick >= CombatConfig.ThrowTotalWhiffTicks)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 0;
                fighter.VelX = 0;
                fighter.VelY = 0;
                return false;
            }

            fighter.ActionTick++;
            fighter.VelX = 0;
            fighter.VelY = 0;
            return true;
        }

        internal static bool AdvanceThrowRecovery(ref FighterState fighter)
        {
            if (fighter.ActionTick >= fighter.ThrowRecoveryDuration)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 0;
                fighter.ThrowRecoveryDuration = 0;
                fighter.VelX = 0;
                fighter.VelY = 0;
                return false;
            }

            fighter.ActionTick++;
            fighter.VelX = 0;
            fighter.VelY = 0;
            return true;
        }

        internal static bool AdvanceThrowPair(
            MatchState state,
            ref FighterState p1,
            ref FighterState p2,
            bool allowInputAndHits,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            bool p1Throwing = p1.Action == FighterAction.Throwing && p2.Action == FighterAction.Thrown;
            bool p2Throwing = p2.Action == FighterAction.Throwing && p1.Action == FighterAction.Thrown;
            if (!p1Throwing && !p2Throwing)
            {
                return false;
            }

            p1.ActionTick++;
            p2.ActionTick++;
            p1.VelX = 0;
            p1.VelY = 0;
            p2.VelX = 0;
            p2.VelY = 0;

            if (!allowInputAndHits)
            {
                if (p1.ActionTick >= CombatConfig.ThrowAnimTicks)
                {
                    p1.Action = FighterAction.Standing;
                    p1.ActionTick = 0;
                    p2.Action = FighterAction.Standing;
                    p2.ActionTick = 0;
                }

                return true;
            }

            if (p1Throwing)
            {
                if (p2.ActionTick <= CombatConfig.ThrowTechWindow &&
                    HasThrowTechInput(p2, state.P2InputHistory, currentTick))
                {
                    ExecuteThrowTech(ref p1, ref p2, techerPlayer: 2, otherPlayer: 1, currentTick, eventTick, events);
                    return true;
                }

                if (p1.ActionTick >= CombatConfig.ThrowAnimTicks)
                {
                    FinishThrowLand(state, ref p1, 1, ref p2, 2, eventTick, events);
                }
            }
            else
            {
                if (p1.ActionTick <= CombatConfig.ThrowTechWindow &&
                    HasThrowTechInput(p1, state.P1InputHistory, currentTick))
                {
                    ExecuteThrowTech(ref p1, ref p2, techerPlayer: 1, otherPlayer: 2, currentTick, eventTick, events);
                    return true;
                }

                if (p2.ActionTick >= CombatConfig.ThrowAnimTicks)
                {
                    FinishThrowLand(state, ref p2, 2, ref p1, 1, eventTick, events);
                }
            }

            return true;
        }

        internal static void ResolveThrows(
            MatchState state,
            ref FighterState p1,
            ref FighterState p2,
            FrameInput p1Input,
            FrameInput p2Input,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            if (state.IsRoundOver || state.HitstopTicks > 0)
            {
                return;
            }

            bool p1Active = IsThrowActive(p1);
            bool p2Active = IsThrowActive(p2);
            if (!p1Active && !p2Active)
            {
                return;
            }

            if (p1.Y != 0 || p2.Y != 0)
            {
                return;
            }

            int dist = Math.Abs(p1.X - p2.X);
            if (dist > CombatConfig.ThrowRange)
            {
                return;
            }

            // Hai người cùng ném bắt được nhau cùng tick -> tự động gỡ.
            if (p1Active && p2Active)
            {
                ExecuteThrowTech(ref p1, ref p2, techerPlayer: 0, otherPlayer: 0, currentTick, eventTick, events);
                return;
            }

            if (p1Active && CanBeThrown(p2))
            {
                StartThrowGrab(ref p1, 1, p1Input, ref p2, 2, currentTick, eventTick, events);
            }
            else if (p2Active && CanBeThrown(p1))
            {
                StartThrowGrab(ref p2, 2, p2Input, ref p1, 1, currentTick, eventTick, events);
            }
        }

        private static bool IsThrowActive(FighterState fighter)
        {
            return fighter.Action == FighterAction.ThrowAttempt &&
                   fighter.ActionTick >= CombatConfig.ThrowStartup &&
                   fighter.ActionTick <= CombatConfig.ThrowStartup + CombatConfig.ThrowActive - 1;
        }

        private static bool CanBeThrown(FighterState target)
        {
            if (target.Y != 0 || SpecialSystem.IsInvulnerable(target))
            {
                return false;
            }

            switch (target.Action)
            {
                case FighterAction.Standing:
                case FighterAction.Crouching:
                case FighterAction.JumpSquat:
                case FighterAction.Landing:
                case FighterAction.ThrowAttempt:
                    return true;
                case FighterAction.Attacking:
                    return target.CurrentAttackStance != AttackStance.Airborne;
                default:
                    return false;
            }
        }

        private static void StartThrowAttempt(ref FighterState fighter, int consumedTick)
        {
            fighter.Action = FighterAction.ThrowAttempt;
            fighter.ActionTick = 1;
            fighter.CurrentMove = null;
            fighter.CurrentMoveStrength = AttackStrength.None;
            fighter.CurrentAttackStance = AttackStance.Standing;
            fighter.CurrentMoveKind = MoveKind.None;
            fighter.HasHitCurrentMove = false;
            fighter.LastContactTick = -1;
            fighter.ChainCancelTicksRemaining = 0;
            fighter.StartedViaChainCancel = false;
            fighter.PendingJumpVelX = 0;
            fighter.VelX = 0;
            fighter.VelY = 0;
            fighter.LastConsumedAttackTick = consumedTick;
        }

        private static void StartThrowGrab(
            ref FighterState thrower,
            int throwerNum,
            FrameInput throwerInput,
            ref FighterState victim,
            int victimNum,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            int backDir = thrower.FacingRight ? -1 : 1;
            bool throwBackward = throwerInput.HorizontalDirection == backDir;

            int throwDir = thrower.FacingRight ? 1 : -1;
            if (throwBackward)
            {
                throwDir = -throwDir;
            }

            int targetX = StageBounds.ClampToStage(thrower.X + throwDir * CombatConfig.ThrowLandDistance);

            thrower.Action = FighterAction.Throwing;
            thrower.ActionTick = 0;
            thrower.ThrowBackward = throwBackward;
            thrower.ThrowGrabTick = currentTick;
            thrower.CurrentMove = null;
            thrower.CurrentMoveStrength = AttackStrength.None;
            thrower.CurrentMoveKind = MoveKind.None;
            thrower.HasHitCurrentMove = false;
            thrower.ChainCancelTicksRemaining = 0;
            thrower.VelX = 0;
            thrower.VelY = 0;

            victim.Action = FighterAction.Thrown;
            victim.ActionTick = 0;
            victim.ThrowBackward = throwBackward;
            victim.ThrowStartX = victim.X;
            victim.ThrowTargetX = targetX;
            victim.ThrowGrabTick = currentTick;
            victim.CurrentMove = null;
            victim.CurrentMoveStrength = AttackStrength.None;
            victim.CurrentAttackStance = AttackStance.Standing;
            victim.CurrentMoveKind = MoveKind.None;
            victim.HasHitCurrentMove = false;
            victim.ChainCancelTicksRemaining = 0;
            victim.PendingJumpVelX = 0;
            victim.IsCrouchBlocking = false;
            victim.VelX = 0;
            victim.VelY = 0;

            int midX = (thrower.X + victim.X) / 2;
            events.Add(new CombatEvent(
                CombatEventType.ThrowGrab,
                throwerNum,
                victimNum,
                AttackStrength.None,
                midX,
                900,
                eventTick));
        }

        private static bool HasThrowTechInput(FighterState victim, InputHistory history, int currentTick)
        {
            if (history == null)
            {
                return false;
            }

            int lightPress = history.FindLatestPressTick(InputButtons.Light, 2, currentTick);
            int medPress = history.FindLatestPressTick(InputButtons.Medium, 2, currentTick);
            if (lightPress < 0 || medPress < 0)
            {
                return false;
            }

            if (Math.Abs(lightPress - medPress) > 1)
            {
                return false;
            }

            int maxPress = Math.Max(lightPress, medPress);
            int minPress = Math.Min(lightPress, medPress);

            return maxPress == currentTick &&
                   minPress >= victim.ThrowGrabTick &&
                   maxPress > victim.LastConsumedAttackTick;
        }

        private static void ExecuteThrowTech(
            ref FighterState p1,
            ref FighterState p2,
            int techerPlayer,
            int otherPlayer,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            int p1X = p1.X;
            int p2X = p2.X;
            SeparateForTech(ref p1X, ref p2X, p1.FacingRight);
            p1.X = p1X;
            p2.X = p2X;

            if (p1X != p2X)
            {
                bool p1IsLeft = p1X < p2X;
                p1.FacingRight = p1IsLeft;
                p2.FacingRight = !p1IsLeft;
            }

            SetThrowRecovering(ref p1, CombatConfig.ThrowTechRecovery, currentTick);
            SetThrowRecovering(ref p2, CombatConfig.ThrowTechRecovery, currentTick);

            int midX = (p1.X + p2.X) / 2;
            events.Add(new CombatEvent(
                CombatEventType.ThrowTech,
                techerPlayer,
                otherPlayer,
                AttackStrength.None,
                midX,
                1000,
                eventTick));
        }

        private static void FinishThrowLand(
            MatchState state,
            ref FighterState thrower,
            int throwerNum,
            ref FighterState victim,
            int victimNum,
            int eventTick,
            List<CombatEvent> events)
        {
            int throwDir = thrower.FacingRight ? 1 : -1;
            if (thrower.ThrowBackward)
            {
                throwDir = -throwDir;
            }

            int throwerX = thrower.X;
            int victimX = StageBounds.ClampToStage(throwerX + throwDir * CombatConfig.ThrowLandDistance);

            // Nếu bị chặn sát biên gần người ném, đẩy hai người tách ra theo pushbox.
            if (throwerNum == 1)
            {
                StageBounds.ResolvePushboxOverlap(ref throwerX, ref victimX, thrower.FacingRight);
            }
            else
            {
                StageBounds.ResolvePushboxOverlap(ref victimX, ref throwerX, victim.FacingRight);
            }

            thrower.X = StageBounds.ClampToStage(throwerX);
            victim.X = StageBounds.ClampToStage(victimX);
            victim.Y = 0;

            if (thrower.X != victim.X)
            {
                thrower.FacingRight = thrower.X < victim.X;
            }

            // Ném không giảm sát thương theo combo.
            victim.ComboCount = 1;
            victim.ComboDamage = CombatConfig.ThrowDamage;
            int newHealth = victim.Health - CombatConfig.ThrowDamage;
            victim.Health = newHealth > 0 ? newHealth : 0;
            MeterSystem.OnThrowLand(ref thrower, ref victim);

            events.Add(new CombatEvent(
                CombatEventType.ThrowLand,
                throwerNum,
                victimNum,
                AttackStrength.Heavy,
                victim.X,
                0,
                eventTick));

            SetThrowRecovering(ref thrower, CombatConfig.ThrowRecovery, thrower.LastConsumedAttackTick);

            if (victim.Health <= 0)
            {
                state.IsRoundOver = true;
                state.HitstopTicks = CombatConfig.KoHitstop;
                state.RoundWinner = throwerNum == 1 ? MatchWinner.Player1 : MatchWinner.Player2;

                int awayDir = HitResolver.ComputeAwayDirection(thrower.X, victim.X, thrower.FacingRight);
                HitResolver.LaunchForKO(ref victim, awayDir);

                events.Add(new CombatEvent(
                    CombatEventType.KO,
                    throwerNum,
                    victimNum,
                    AttackStrength.Heavy,
                    victim.X,
                    0,
                    eventTick));
                return;
            }

            victim.Action = FighterAction.KnockedDown;
            victim.ActionTick = 0;
            victim.KnockdownDuration = CombatConfig.KnockdownTicks;
            victim.VelX = 0;
            victim.VelY = 0;
            victim.PushbackTicksRemaining = 0;
            victim.PushbackPerTick = 0;
            victim.PushbackFirstTickExtra = 0;
            victim.PushbackDir = 0;
        }

        private static void SetThrowRecovering(ref FighterState fighter, int duration, int consumedTick)
        {
            fighter.Action = FighterAction.ThrowRecovering;
            fighter.ActionTick = 0;
            fighter.ThrowRecoveryDuration = duration;
            fighter.CurrentMove = null;
            fighter.CurrentMoveStrength = AttackStrength.None;
            fighter.CurrentAttackStance = AttackStance.Standing;
            fighter.CurrentMoveKind = MoveKind.None;
            fighter.HasHitCurrentMove = false;
            fighter.ChainCancelTicksRemaining = 0;
            fighter.VelX = 0;
            fighter.VelY = 0;
            if (consumedTick > fighter.LastConsumedAttackTick)
            {
                fighter.LastConsumedAttackTick = consumedTick;
            }
        }

        private static void SeparateForTech(ref int p1X, ref int p2X, bool p1FacingRight)
        {
            p1X = StageBounds.ClampToStage(p1X);
            p2X = StageBounds.ClampToStage(p2X);

            int diff = p2X - p1X;
            int dist = Math.Abs(diff);
            if (dist >= CombatConfig.ThrowTechSeparation)
            {
                return;
            }

            int need = CombatConfig.ThrowTechSeparation - dist;
            int pushP1Dir = p1X < p2X ? -1 : p1X > p2X ? 1 : (p1FacingRight ? -1 : 1);
            int pushP2Dir = -pushP1Dir;

            int half = need / 2;
            int p1Push = half + (need % 2);
            int p2Push = half;

            p1X += pushP1Dir * p1Push;
            p2X += pushP2Dir * p2Push;

            if (p1X < MoveConfig.StageMinX)
            {
                int ov = MoveConfig.StageMinX - p1X;
                p1X = MoveConfig.StageMinX;
                p2X = StageBounds.ClampToStage(p2X + ov);
            }
            else if (p1X > MoveConfig.StageMaxX)
            {
                int ov = p1X - MoveConfig.StageMaxX;
                p1X = MoveConfig.StageMaxX;
                p2X = StageBounds.ClampToStage(p2X - ov);
            }

            if (p2X < MoveConfig.StageMinX)
            {
                int ov = MoveConfig.StageMinX - p2X;
                p2X = MoveConfig.StageMinX;
                p1X = StageBounds.ClampToStage(p1X + ov);
            }
            else if (p2X > MoveConfig.StageMaxX)
            {
                int ov = p2X - MoveConfig.StageMaxX;
                p2X = MoveConfig.StageMaxX;
                p1X = StageBounds.ClampToStage(p1X - ov);
            }
        }
    }
}
