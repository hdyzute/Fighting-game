using GamePK.Combat;
using GamePK.Flow;
using UnityEngine;

namespace GamePK.Runtime
{
    public static class GameSession
    {
        public const string MenuSceneName = "Menu";
        public const string ArenaSceneName = "Arena";
        public const float FadeDurationSeconds = 0.2f;

        private static GameFlow _flow;
        private static bool _hasPendingSceneFadeIn;
        private static bool _hasLaunchedFromMenu;

        public static GameFlow Flow
        {
            get
            {
                EnsureInitialized();
                return _flow;
            }
        }

        public static void EnsureInitialized()
        {
            if (_flow != null)
            {
                return;
            }

            _flow = new GameFlow(new PlayerPrefsSettingsStorage(), FlowScreen.Title);
            ApplyGlobalSettings(_flow.Settings);
        }

        public static bool ConsumeSceneFadeIn()
        {
            bool pending = _hasPendingSceneFadeIn;
            _hasPendingSceneFadeIn = false;
            return pending;
        }

        public static void MarkPendingSceneFadeIn()
        {
            _hasPendingSceneFadeIn = true;
        }

        public static void MarkLaunchedFromMenu()
        {
            _hasLaunchedFromMenu = true;
        }

        public static void InitializeArenaMatch(
            out bool trainingMode,
            MatchOpponentManager opponent,
            TrainingSession training,
            CombatAudio combatAudio,
            CameraShake cameraShake)
        {
            FlowMatchConfig initialConfig = EnsureArenaMatchConfig();
            trainingMode = initialConfig.IsTraining;
            opponent.SetMode(ToOpponentMode(initialConfig.Opponent));
            if (trainingMode)
            {
                training.OnEnterTrainingMode();
            }

            ApplyArenaSettings(Flow.Settings, combatAudio, cameraShake);
        }

        public static void SyncMatchMode(bool trainingMode, CpuOpponentMode opponentMode)
        {
            FlowOpponentKind opp = ToFlowOpponent(trainingMode, opponentMode);
            Flow.SyncActiveMatch(new FlowMatchConfig(trainingMode, opp));
        }

        public static FlowMatchConfig EnsureArenaMatchConfig()
        {
            EnsureInitialized();
            if (!_hasLaunchedFromMenu && _flow.CurrentScreen != FlowScreen.Playing)
            {
                FlowMatchConfig fallback = new FlowMatchConfig(false, FlowOpponentKind.CpuNormal);
                _flow.EnterPlayingDirectly(fallback);
            }

            return _flow.ActiveMatch;
        }

        public static void ApplyGlobalSettings(GameSettingsData settings)
        {
            if (settings == null)
            {
                return;
            }

            settings.Clamp();
            AudioListener.volume = settings.MasterVolume / (float)GameSettingsData.MaxVolume;

            // Khóa trần 60 FPS (khớp 1:1 với 60 tick chiến đấu) khi tắt VSync để GPU không bão hòa hàng đợi D3D12/DWM gây giật khung.
            if (QualitySettings.vSyncCount == 0 && Application.targetFrameRate != 60)
            {
                Application.targetFrameRate = 60;
            }

            if (Screen.fullScreen != settings.Fullscreen)
            {
                Screen.fullScreen = settings.Fullscreen;
            }
        }

        public static void ApplyArenaSettings(GameSettingsData settings, CombatAudio combatAudio, CameraShake cameraShake)
        {
            if (settings == null)
            {
                return;
            }

            ApplyGlobalSettings(settings);

            if (combatAudio != null)
            {
                float sfxScale = settings.SfxVolume / (float)GameSettingsData.MaxVolume;
                float voiceScale = settings.VoiceVolume / (float)GameSettingsData.MaxVolume;
                combatAudio.SetVolumes(sfxScale, voiceScale);
            }

            if (cameraShake != null)
            {
                cameraShake.SetEnabled(settings.ScreenShake);
            }
        }

        public static CpuOpponentMode ToOpponentMode(FlowOpponentKind opponent)
        {
            switch (opponent)
            {
                case FlowOpponentKind.CpuEasy:
                    return CpuOpponentMode.CpuEasy;
                case FlowOpponentKind.CpuNormal:
                    return CpuOpponentMode.CpuNormal;
                case FlowOpponentKind.CpuHard:
                    return CpuOpponentMode.CpuHard;
                case FlowOpponentKind.Human:
                case FlowOpponentKind.Dummy:
                default:
                    return CpuOpponentMode.Human;
            }
        }

        public static FlowOpponentKind ToFlowOpponent(bool isTraining, CpuOpponentMode mode)
        {
            if (isTraining)
            {
                return FlowOpponentKind.Dummy;
            }

            switch (mode)
            {
                case CpuOpponentMode.CpuEasy:
                    return FlowOpponentKind.CpuEasy;
                case CpuOpponentMode.CpuNormal:
                    return FlowOpponentKind.CpuNormal;
                case CpuOpponentMode.CpuHard:
                    return FlowOpponentKind.CpuHard;
                case CpuOpponentMode.Human:
                default:
                    return FlowOpponentKind.Human;
            }
        }

        public static FlowMatchWinner ToFlowWinner(MatchWinner winner)
        {
            switch (winner)
            {
                case MatchWinner.Player1:
                    return FlowMatchWinner.Player1;
                case MatchWinner.Player2:
                    return FlowMatchWinner.Player2;
                case MatchWinner.None:
                default:
                    return FlowMatchWinner.Draw;
            }
        }
    }
}
