using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    internal static class CombatVisualEvents
    {
        private const float UnitsToMeters = 1f / MatchState.UnitsPerMeter;

        public static bool HasKoEvent(System.Collections.Generic.IReadOnlyList<CombatEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Type == CombatEventType.KO)
                {
                    return true;
                }
            }

            return false;
        }

        public static void Handle(
            CombatEvent ev,
            MatchState state,
            bool koThisTick,
            FeelSettings feel,
            HitEffects hitEffects,
            CameraShake cameraShake,
            FighterView fighterView,
            ref bool koSlowMoPending,
            ref float koSlowMoRemaining,
            System.Action<MatchState> resetRoundVisuals)
        {
            switch (ev.Type)
            {
                case CombatEventType.Hit:
                    fighterView.NotifyHitReceived(ev.Target, ev.Strength);
                    if (!koThisTick)
                    {
                        StrengthFeelProfile profile = feel.GetProfile(ev.Strength, false);
                        float hitstopSec = state.HitstopTicks / (float)TickClock.TicksPerSecond;
                        hitEffects.SpawnHit(ToWorld(ev.X, ev.Y), GetAttackDir(ev.Player, state), ev.Strength, false, feel);
                        cameraShake.Trigger(profile.CameraShakeAmplitude, hitstopSec);
                        fighterView.ApplySquash(ev.Target, profile.SquashPercent);
                    }
                    break;

                case CombatEventType.Blocked:
                {
                    StrengthFeelProfile profile = feel.GetProfile(ev.Strength, false);
                    float hitstopSec = state.HitstopTicks / (float)TickClock.TicksPerSecond;
                    float shakeRatio = feel.BlockShakeRatio > 0f ? feel.BlockShakeRatio : 0.5f;
                    hitEffects.SpawnBlock(ToWorld(ev.X, ev.Y), GetAttackDir(ev.Player, state), ev.Strength, feel);
                    cameraShake.Trigger(profile.CameraShakeAmplitude * shakeRatio, hitstopSec);
                    break;
                }

                case CombatEventType.KO:
                {
                    StrengthFeelProfile koProfile = feel.GetProfile(ev.Strength, true);
                    float koHitstopSec = CombatConfig.KoHitstop / (float)TickClock.TicksPerSecond;
                    hitEffects.SpawnHit(ToWorld(ev.X, ev.Y), GetAttackDir(ev.Player, state), ev.Strength, true, feel);
                    cameraShake.Trigger(koProfile.CameraShakeAmplitude, koHitstopSec);
                    if (ev.Target == 1 || ev.Target == 0) fighterView.ApplySquash(1, koProfile.SquashPercent);
                    if (ev.Target == 2 || ev.Target == 0) fighterView.ApplySquash(2, koProfile.SquashPercent);
                    koSlowMoPending = true;
                    koSlowMoRemaining = 0f;
                    break;
                }

                case CombatEventType.JumpStarted:
                    hitEffects.SpawnDust(ToWorld(ev.X, ev.Y), false);
                    break;

                case CombatEventType.Landed:
                    hitEffects.SpawnDust(ToWorld(ev.X, ev.Y), (ev.Player == 1 ? state.P1 : state.P2).Action == FighterAction.KnockedDown);
                    break;

                case CombatEventType.RoundStart:
                    if (state.Tick > 0) resetRoundVisuals(state);
                    break;

                case CombatEventType.ThrowLand:
                    cameraShake.Trigger(feel.GetProfile(AttackStrength.Heavy, false).CameraShakeAmplitude, 0.22f);
                    hitEffects.SpawnDust(ToWorld(ev.X, 0), true);
                    break;

                case CombatEventType.ThrowTech:
                    hitEffects.SpawnThrowTech(ToWorld(ev.X, ev.Y), feel);
                    break;

                case CombatEventType.ProjectileSpawned:
                    hitEffects.SpawnBlock(ToWorld(ev.X, ev.Y), GetAttackDir(ev.Player, state), AttackStrength.Light, feel);
                    break;

                case CombatEventType.ProjectileClash:
                    hitEffects.SpawnThrowTech(ToWorld(ev.X, ev.Y), feel);
                    break;

                case CombatEventType.SuperActivated:
                    hitEffects.SpawnThrowTech(ToWorld(ev.X, ev.Y + 1000), feel);
                    cameraShake.Trigger(feel.GetProfile(AttackStrength.Heavy, false).CameraShakeAmplitude, 0.25f);
                    break;
            }
        }

        private static Vector3 ToWorld(int x, int y) => new Vector3(x * UnitsToMeters, y * UnitsToMeters, 0f);

        private static int GetAttackDir(int player, MatchState state) =>
            player == 1 ? (state.P1.FacingRight ? 1 : -1) : player == 2 ? (state.P2.FacingRight ? 1 : -1) : 1;
    }
}
