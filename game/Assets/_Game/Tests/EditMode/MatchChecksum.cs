using System.Collections.Generic;
using GamePK.Combat;
using GamePK.Flow;

namespace GamePK.Tests.EditMode
{
    public static class MatchChecksum
    {
        public const ulong FnvOffsetBasis = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        public static ulong Compute(Match match)
        {
            ulong h = FnvOffsetBasis;
            if (match == null || match.State == null)
            {
                return h;
            }

            MatchState s = match.State;
            h = MixInt(h, s.Tick);
            h = MixInt(h, (int)s.Phase);
            h = MixInt(h, s.RoundNumber);
            h = MixInt(h, s.P1RoundWins);
            h = MixInt(h, s.P2RoundWins);
            h = MixInt(h, s.TimerTicks);
            h = MixInt(h, s.PhaseTick);
            h = MixBool(h, s.IsRoundOver);
            h = MixInt(h, (int)s.RoundWinner);
            h = MixInt(h, (int)s.MatchWinner);
            h = MixInt(h, s.HitstopTicks);
            h = MixInt(h, s.SuperFreezeTicks);
            h = MixInt(h, s.SuperFreezeCaster);
            h = MixInt(h, s.TrainingFreeTicks);

            h = HashFighter(h, s.P1);
            h = HashFighter(h, s.P2);
            h = HashProjectile(h, s.P1Projectile);
            h = HashProjectile(h, s.P2Projectile);

            IReadOnlyList<CombatEvent> events = match.Events;
            int eventCount = events != null ? events.Count : 0;
            h = MixInt(h, eventCount);
            for (int i = 0; i < eventCount; i++)
            {
                CombatEvent ev = events[i];
                h = MixInt(h, (int)ev.Type);
                h = MixInt(h, ev.Player);
                h = MixInt(h, ev.Target);
                h = MixInt(h, (int)ev.Strength);
                h = MixInt(h, ev.X);
                h = MixInt(h, ev.Y);
                h = MixInt(h, ev.Tick);
                h = MixInt(h, ev.RoundNumber);
            }

            return h;
        }

        public static ulong Combine(ulong acc, ulong tickHash)
        {
            for (int i = 0; i < 8; i++)
            {
                acc ^= (tickHash >> (i * 8)) & 0xFFUL;
                acc *= FnvPrime;
            }

            return acc;
        }

        public static ulong HashFlowStep(ulong acc, GameFlow flow, FlowAction action)
        {
            acc = MixInt(acc, (int)flow.CurrentScreen);
            acc = MixInt(acc, (int)flow.PreviousScreen);
            acc = MixInt(acc, flow.SelectedIndex);
            acc = MixBool(acc, flow.ShouldTickMatch);
            acc = MixBool(acc, flow.ActiveMatch.IsTraining);
            acc = MixInt(acc, (int)flow.ActiveMatch.Opponent);
            acc = MixInt(acc, (int)flow.LastResult.Winner);
            acc = MixInt(acc, flow.LastResult.P1Rounds);
            acc = MixInt(acc, flow.LastResult.P2Rounds);
            acc = MixBool(acc, flow.ActiveMatch.IsVersusCpu);
            acc = MixString(acc, flow.LastResult.Headline);
            acc = MixString(acc, flow.LastResult.ScoreText);
            acc = MixInt(acc, flow.Settings.MasterVolume);
            acc = MixInt(acc, flow.Settings.SfxVolume);
            acc = MixInt(acc, flow.Settings.VoiceVolume);
            acc = MixBool(acc, flow.Settings.ScreenShake);
            acc = MixBool(acc, flow.Settings.Fullscreen);
            acc = MixInt(acc, (int)action.Kind);
            acc = MixBool(acc, action.MatchConfig.IsTraining);
            acc = MixInt(acc, (int)action.MatchConfig.Opponent);
            return acc;
        }

        private static ulong HashFighter(ulong h, FighterState f)
        {
            h = MixInt(h, f.X);
            h = MixInt(h, f.Y);
            h = MixBool(h, f.FacingRight);
            h = MixInt(h, (int)f.Action);
            h = MixInt(h, f.ActionTick);
            h = MixInt(h, f.VelX);
            h = MixInt(h, f.VelY);
            h = MixInt(h, f.Health);
            h = MixInt(h, f.Meter);
            h = MixBool(h, f.CurrentMove != null);
            h = MixInt(h, (int)f.CurrentMoveStrength);
            h = MixInt(h, (int)f.CurrentAttackStance);
            h = MixInt(h, (int)f.CurrentMoveKind);
            h = MixBool(h, f.HasHitCurrentMove);
            h = MixBool(h, f.HasUsedAirAttack);
            h = MixBool(h, f.WasHitInCurrentHitstop);
            h = MixBool(h, f.WasBlockedInCurrentHitstop);
            h = MixBool(h, f.IsCrouchBlocking);
            h = MixInt(h, f.ComboCount);
            h = MixInt(h, f.ComboDamage);
            h = MixBool(h, f.ThrowBackward);
            h = MixInt(h, f.ThrowStartX);
            h = MixInt(h, f.ThrowTargetX);
            h = MixInt(h, f.PendingJumpVelX);
            h = MixInt(h, f.HitstunDuration);
            h = MixInt(h, f.BlockstunDuration);
            h = MixInt(h, f.KnockdownDuration);
            h = MixInt(h, f.ThrowRecoveryDuration);
            h = MixInt(h, f.ThrowGrabTick);
            h = MixBool(h, f.StartedViaChainCancel);
            h = MixInt(h, f.LastConsumedAttackTick);
            h = MixInt(h, f.LastContactTick);
            h = MixInt(h, f.ChainCancelTicksRemaining);
            h = MixInt(h, f.PushbackTicksRemaining);
            h = MixInt(h, f.PushbackPerTick);
            h = MixInt(h, f.PushbackFirstTickExtra);
            h = MixInt(h, f.PushbackDir);
            return h;
        }

        private static ulong HashProjectile(ulong h, ProjectileState p)
        {
            h = MixBool(h, p.Active);
            h = MixInt(h, p.X);
            h = MixInt(h, p.Y);
            h = MixInt(h, p.Width);
            h = MixInt(h, p.Height);
            h = MixInt(h, p.Speed);
            h = MixBool(h, p.FacingRight);
            h = MixBool(h, p.Move != null);
            h = MixInt(h, p.SpawnTick);
            return h;
        }

        private static ulong MixBool(ulong h, bool value)
        {
            return MixByte(h, value ? (byte)1 : (byte)0);
        }

        private static ulong MixInt(ulong h, int value)
        {
            uint u = unchecked((uint)value);
            h = MixByte(h, (byte)(u & 0xFFu));
            h = MixByte(h, (byte)((u >> 8) & 0xFFu));
            h = MixByte(h, (byte)((u >> 16) & 0xFFu));
            h = MixByte(h, (byte)((u >> 24) & 0xFFu));
            return h;
        }

        private static ulong MixString(ulong h, string text)
        {
            if (text == null)
            {
                return MixInt(h, -1);
            }

            h = MixInt(h, text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                h = MixInt(h, text[i]);
            }

            return h;
        }

        private static ulong MixByte(ulong h, byte b)
        {
            h ^= b;
            h *= FnvPrime;
            return h;
        }
    }
}
