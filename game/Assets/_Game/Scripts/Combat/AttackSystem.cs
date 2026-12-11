using System.Collections.Generic;

namespace GamePK.Combat
{
    public static class AttackSystem
    {
        public static AttackPhase GetPhase(FighterState fighter)
        {
            if (fighter.Action != FighterAction.Attacking || fighter.CurrentMove == null)
            {
                return AttackPhase.None;
            }

            MoveData move = fighter.CurrentMove;
            if (fighter.ActionTick < move.ActiveStartTick)
            {
                return AttackPhase.Startup;
            }

            if (fighter.ActionTick <= move.ActiveEndTick)
            {
                return AttackPhase.Active;
            }

            return AttackPhase.Recovery;
        }

        internal static bool TryStartAttack(
            ref FighterState fighter,
            int playerNumber,
            InputHistory history,
            MoveSet moveSet,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            if (moveSet == null || history == null)
            {
                return false;
            }

            // Ưu tiên: Mạnh > Vừa > Nhẹ.
            if (TryStartMove(ref fighter, playerNumber, history, moveSet.Heavy, InputButtons.Heavy, AttackStrength.Heavy, currentTick, eventTick, events))
            {
                return true;
            }

            if (TryStartMove(ref fighter, playerNumber, history, moveSet.Medium, InputButtons.Medium, AttackStrength.Medium, currentTick, eventTick, events))
            {
                return true;
            }

            if (TryStartMove(ref fighter, playerNumber, history, moveSet.Light, InputButtons.Light, AttackStrength.Light, currentTick, eventTick, events))
            {
                return true;
            }

            return false;
        }

        internal static bool AdvanceAttack(ref FighterState fighter)
        {
            if (fighter.CurrentMove == null || fighter.ActionTick >= fighter.CurrentMove.TotalTicks)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 0;
                fighter.CurrentMove = null;
                fighter.CurrentMoveStrength = AttackStrength.None;
                fighter.HasHitCurrentMove = false;
                fighter.VelX = 0;
                fighter.VelY = 0;
                return false;
            }

            fighter.ActionTick++;
            fighter.VelX = 0;
            fighter.VelY = 0;
            return true;
        }

        internal static bool AdvanceHitstun(ref FighterState fighter)
        {
            if (fighter.ActionTick >= fighter.HitstunDuration)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 0;
                fighter.HitstunDuration = 0;
                fighter.PushbackTicksRemaining = 0;
                fighter.PushbackPerTick = 0;
                fighter.PushbackFirstTickExtra = 0;
                fighter.PushbackDir = 0;
                fighter.VelX = 0;
                fighter.VelY = 0;
                return false;
            }

            fighter.ActionTick++;
            fighter.VelX = 0;
            fighter.VelY = 0;
            return true;
        }

        internal static bool AdvanceBlockstun(ref FighterState fighter, FrameInput input)
        {
            if (fighter.ActionTick >= fighter.BlockstunDuration)
            {
                fighter.Action = FighterAction.Standing;
                fighter.ActionTick = 0;
                fighter.BlockstunDuration = 0;
                fighter.IsCrouchBlocking = false;
                fighter.PushbackTicksRemaining = 0;
                fighter.PushbackPerTick = 0;
                fighter.PushbackFirstTickExtra = 0;
                fighter.PushbackDir = 0;
                fighter.VelX = 0;
                fighter.VelY = 0;
                return false;
            }

            fighter.ActionTick++;
            fighter.IsCrouchBlocking = input.VerticalDirection < 0;
            fighter.VelX = 0;
            fighter.VelY = 0;
            return true;
        }

        internal static int ConsumePushbackDelta(ref FighterState fighter)
        {
            bool inStun = fighter.Action == FighterAction.Hitstun || fighter.Action == FighterAction.Blockstun;
            if (!inStun || fighter.PushbackTicksRemaining <= 0)
            {
                return 0;
            }

            int amount = fighter.PushbackPerTick + fighter.PushbackFirstTickExtra;
            fighter.PushbackFirstTickExtra = 0;
            fighter.PushbackTicksRemaining--;
            return fighter.PushbackDir * amount;
        }

        internal static void ApplyPushbackWithCornerTransfer(
            ref int p1X,
            ref int p2X,
            int p1Delta,
            int p2Delta)
        {
            int p1Unapplied = 0;
            if (p1Delta != 0)
            {
                int target = p1X + p1Delta;
                int clamped = ClampStageX(target);
                p1Unapplied = target - clamped;
                p1X = clamped;
            }

            int p2Unapplied = 0;
            if (p2Delta != 0)
            {
                int target = p2X + p2Delta;
                int clamped = ClampStageX(target);
                p2Unapplied = target - clamped;
                p2X = clamped;
            }

            if (p2Unapplied != 0)
            {
                p1X -= p2Unapplied;
            }

            if (p1Unapplied != 0)
            {
                p2X -= p1Unapplied;
            }
        }

        private static bool TryStartMove(
            ref FighterState fighter,
            int playerNumber,
            InputHistory history,
            MoveData move,
            InputButtons button,
            AttackStrength strength,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            if (move == null)
            {
                return false;
            }

            int pressTick = history.FindLatestPressTick(button, MoveConfig.InputBufferTicks, currentTick);
            if (pressTick < 0 || pressTick <= fighter.LastConsumedAttackTick)
            {
                return false;
            }

            fighter.Action = FighterAction.Attacking;
            fighter.ActionTick = 1;
            fighter.CurrentMove = move;
            fighter.CurrentMoveStrength = strength;
            fighter.HasHitCurrentMove = false;
            fighter.VelX = 0;
            fighter.VelY = 0;
            fighter.LastConsumedAttackTick = pressTick;

            events.Add(new CombatEvent(
                CombatEventType.AttackStarted,
                playerNumber,
                0,
                strength,
                fighter.X,
                fighter.Y,
                eventTick));

            return true;
        }

        private static int ClampStageX(int x)
        {
            if (x < MoveConfig.StageMinX)
            {
                return MoveConfig.StageMinX;
            }

            if (x > MoveConfig.StageMaxX)
            {
                return MoveConfig.StageMaxX;
            }

            return x;
        }
    }
}
