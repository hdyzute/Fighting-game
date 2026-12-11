using System;

namespace GamePK.Flow
{
    public sealed class GameFlow
    {
        public static readonly string[] MainMenuItems =
        {
            "VERSUS CPU",
            "VERSUS PLAYER",
            "TRAINING",
            "CONTROLS",
            "SETTINGS",
            "QUIT"
        };

        public static readonly string[] CpuSelectItems =
        {
            "EASY",
            "NORMAL",
            "HARD"
        };

        public static readonly string[] PauseItems =
        {
            "RESUME",
            "RESTART",
            "CONTROLS",
            "MAIN MENU"
        };

        public static readonly string[] ResultsItems =
        {
            "REMATCH",
            "MAIN MENU"
        };

        public static readonly string[] SettingsItems =
        {
            "MASTER VOLUME",
            "SFX VOLUME",
            "VOICE VOLUME",
            "SCREEN SHAKE",
            "FULLSCREEN"
        };

        public static readonly string[] QuitConfirmItems =
        {
            "YES",
            "NO"
        };

        private const int DefaultCpuIndex = 1;
        private const int DefaultQuitIndex = 1;

        private readonly ISettingsStorage _storage;
        private int _mainMenuIndex;

        public FlowScreen CurrentScreen { get; private set; }
        public FlowScreen PreviousScreen { get; private set; }
        public int SelectedIndex { get; private set; }
        public GameSettingsData Settings { get; }
        public FlowMatchConfig ActiveMatch { get; private set; }
        public FlowResultData LastResult { get; private set; }

        public bool ShouldTickMatch => CurrentScreen == FlowScreen.Playing;

        public GameFlow(ISettingsStorage storage = null, FlowScreen initialScreen = FlowScreen.Title)
        {
            _storage = storage;
            Settings = storage != null ? (storage.Load() ?? new GameSettingsData()) : new GameSettingsData();
            Settings.Clamp();

            CurrentScreen = initialScreen;
            PreviousScreen = initialScreen;
            SelectedIndex = 0;
            _mainMenuIndex = 0;
            ActiveMatch = new FlowMatchConfig(false, FlowOpponentKind.CpuNormal);
        }

        public void EnterPlayingDirectly(FlowMatchConfig config)
        {
            ActiveMatch = config;
            PreviousScreen = FlowScreen.MainMenu;
            CurrentScreen = FlowScreen.Playing;
            SelectedIndex = 0;
        }

        public void SyncActiveMatch(FlowMatchConfig config)
        {
            ActiveMatch = config;
        }

        public void NotifyMatchEnded(FlowMatchWinner winner, int p1Rounds, int p2Rounds)
        {
            LastResult = new FlowResultData(winner, p1Rounds, p2Rounds, ActiveMatch.IsVersusCpu);
            PreviousScreen = FlowScreen.Playing;
            CurrentScreen = FlowScreen.Results;
            SelectedIndex = 0;
        }

        public FlowAction HandleCommand(FlowCommand command)
        {
            if (command == FlowCommand.None)
            {
                return new FlowAction(FlowActionKind.None);
            }

            switch (CurrentScreen)
            {
                case FlowScreen.Title:
                    return HandleTitle(command);
                case FlowScreen.MainMenu:
                    return HandleMainMenu(command);
                case FlowScreen.CpuSelect:
                    return HandleCpuSelect(command);
                case FlowScreen.Playing:
                    return HandlePlaying(command);
                case FlowScreen.Pause:
                    return HandlePause(command);
                case FlowScreen.Results:
                    return HandleResults(command);
                case FlowScreen.Controls:
                    return HandleControls(command);
                case FlowScreen.Settings:
                    return HandleSettings(command);
                case FlowScreen.QuitConfirm:
                    return HandleQuitConfirm(command);
                default:
                    return new FlowAction(FlowActionKind.None);
            }
        }

        public string GetSettingValueText(int index)
        {
            switch (index)
            {
                case 0:
                    return FormatVolumeBar(Settings.MasterVolume);
                case 1:
                    return FormatVolumeBar(Settings.SfxVolume);
                case 2:
                    return FormatVolumeBar(Settings.VoiceVolume);
                case 3:
                    return Settings.ScreenShake ? "ON" : "OFF";
                case 4:
                    return Settings.Fullscreen ? "ON" : "OFF";
                default:
                    return string.Empty;
            }
        }

        private FlowAction HandleTitle(FlowCommand command)
        {
            PreviousScreen = FlowScreen.Title;
            CurrentScreen = FlowScreen.MainMenu;
            _mainMenuIndex = 0;
            SelectedIndex = 0;
            return new FlowAction(FlowActionKind.Confirmed, FlowMenuSound.Confirm);
        }

        private FlowAction HandleMainMenu(FlowCommand command)
        {
            if (command == FlowCommand.Up)
            {
                _mainMenuIndex = WrapIndex(_mainMenuIndex - 1, MainMenuItems.Length);
                SelectedIndex = _mainMenuIndex;
                return new FlowAction(FlowActionKind.Moved, FlowMenuSound.Move);
            }

            if (command == FlowCommand.Down)
            {
                _mainMenuIndex = WrapIndex(_mainMenuIndex + 1, MainMenuItems.Length);
                SelectedIndex = _mainMenuIndex;
                return new FlowAction(FlowActionKind.Moved, FlowMenuSound.Move);
            }

            if (command == FlowCommand.Back)
            {
                PreviousScreen = FlowScreen.MainMenu;
                CurrentScreen = FlowScreen.Title;
                SelectedIndex = 0;
                return new FlowAction(FlowActionKind.Backed, FlowMenuSound.Back);
            }

            if (command != FlowCommand.Confirm)
            {
                return new FlowAction(FlowActionKind.None);
            }

            switch (_mainMenuIndex)
            {
                case 0:
                    PreviousScreen = FlowScreen.MainMenu;
                    CurrentScreen = FlowScreen.CpuSelect;
                    SelectedIndex = DefaultCpuIndex;
                    return new FlowAction(FlowActionKind.Confirmed, FlowMenuSound.Confirm);
                case 1:
                    return StartMatch(new FlowMatchConfig(false, FlowOpponentKind.Human));
                case 2:
                    return StartMatch(new FlowMatchConfig(true, FlowOpponentKind.Dummy));
                case 3:
                    PreviousScreen = FlowScreen.MainMenu;
                    CurrentScreen = FlowScreen.Controls;
                    SelectedIndex = 0;
                    return new FlowAction(FlowActionKind.Confirmed, FlowMenuSound.Confirm);
                case 4:
                    PreviousScreen = FlowScreen.MainMenu;
                    CurrentScreen = FlowScreen.Settings;
                    SelectedIndex = 0;
                    return new FlowAction(FlowActionKind.Confirmed, FlowMenuSound.Confirm);
                case 5:
                    PreviousScreen = FlowScreen.MainMenu;
                    CurrentScreen = FlowScreen.QuitConfirm;
                    SelectedIndex = DefaultQuitIndex;
                    return new FlowAction(FlowActionKind.Confirmed, FlowMenuSound.Confirm);
                default:
                    return new FlowAction(FlowActionKind.None);
            }
        }

        private FlowAction HandleCpuSelect(FlowCommand command)
        {
            if (command == FlowCommand.Up)
            {
                SelectedIndex = WrapIndex(SelectedIndex - 1, CpuSelectItems.Length);
                return new FlowAction(FlowActionKind.Moved, FlowMenuSound.Move);
            }

            if (command == FlowCommand.Down)
            {
                SelectedIndex = WrapIndex(SelectedIndex + 1, CpuSelectItems.Length);
                return new FlowAction(FlowActionKind.Moved, FlowMenuSound.Move);
            }

            if (command == FlowCommand.Back)
            {
                PreviousScreen = FlowScreen.CpuSelect;
                CurrentScreen = FlowScreen.MainMenu;
                SelectedIndex = _mainMenuIndex;
                return new FlowAction(FlowActionKind.Backed, FlowMenuSound.Back);
            }

            if (command != FlowCommand.Confirm)
            {
                return new FlowAction(FlowActionKind.None);
            }

            FlowOpponentKind opponent;
            if (SelectedIndex == 0)
            {
                opponent = FlowOpponentKind.CpuEasy;
            }
            else if (SelectedIndex == 2)
            {
                opponent = FlowOpponentKind.CpuHard;
            }
            else
            {
                opponent = FlowOpponentKind.CpuNormal;
            }

            return StartMatch(new FlowMatchConfig(false, opponent));
        }

        private FlowAction HandlePlaying(FlowCommand command)
        {
            if (command == FlowCommand.Pause)
            {
                PreviousScreen = FlowScreen.Playing;
                CurrentScreen = FlowScreen.Pause;
                SelectedIndex = 0;
                return new FlowAction(FlowActionKind.Confirmed, FlowMenuSound.Confirm);
            }

            return new FlowAction(FlowActionKind.None);
        }

        private FlowAction HandlePause(FlowCommand command)
        {
            if (command == FlowCommand.Up)
            {
                SelectedIndex = WrapIndex(SelectedIndex - 1, PauseItems.Length);
                return new FlowAction(FlowActionKind.Moved, FlowMenuSound.Move);
            }

            if (command == FlowCommand.Down)
            {
                SelectedIndex = WrapIndex(SelectedIndex + 1, PauseItems.Length);
                return new FlowAction(FlowActionKind.Moved, FlowMenuSound.Move);
            }

            if (command == FlowCommand.Pause || command == FlowCommand.Back)
            {
                PreviousScreen = FlowScreen.Pause;
                CurrentScreen = FlowScreen.Playing;
                SelectedIndex = 0;
                return new FlowAction(FlowActionKind.Backed, FlowMenuSound.Back);
            }

            if (command != FlowCommand.Confirm)
            {
                return new FlowAction(FlowActionKind.None);
            }

            switch (SelectedIndex)
            {
                case 0:
                    PreviousScreen = FlowScreen.Pause;
                    CurrentScreen = FlowScreen.Playing;
                    SelectedIndex = 0;
                    return new FlowAction(FlowActionKind.Confirmed, FlowMenuSound.Confirm);
                case 1:
                    PreviousScreen = FlowScreen.Pause;
                    CurrentScreen = FlowScreen.Playing;
                    SelectedIndex = 0;
                    return new FlowAction(FlowActionKind.RestartMatch, FlowMenuSound.Confirm, ActiveMatch);
                case 2:
                    PreviousScreen = FlowScreen.Pause;
                    CurrentScreen = FlowScreen.Controls;
                    SelectedIndex = 0;
                    return new FlowAction(FlowActionKind.Confirmed, FlowMenuSound.Confirm);
                case 3:
                    return ReturnToMainMenu();
                default:
                    return new FlowAction(FlowActionKind.None);
            }
        }

        private FlowAction HandleResults(FlowCommand command)
        {
            if (command == FlowCommand.Up)
            {
                SelectedIndex = WrapIndex(SelectedIndex - 1, ResultsItems.Length);
                return new FlowAction(FlowActionKind.Moved, FlowMenuSound.Move);
            }

            if (command == FlowCommand.Down)
            {
                SelectedIndex = WrapIndex(SelectedIndex + 1, ResultsItems.Length);
                return new FlowAction(FlowActionKind.Moved, FlowMenuSound.Move);
            }

            if (command != FlowCommand.Confirm)
            {
                return new FlowAction(FlowActionKind.None);
            }

            if (SelectedIndex == 0)
            {
                PreviousScreen = FlowScreen.Results;
                CurrentScreen = FlowScreen.Playing;
                SelectedIndex = 0;
                return new FlowAction(FlowActionKind.RestartMatch, FlowMenuSound.Confirm, ActiveMatch);
            }

            return ReturnToMainMenu();
        }

        private FlowAction HandleControls(FlowCommand command)
        {
            if (command == FlowCommand.Back || (command == FlowCommand.Pause && PreviousScreen == FlowScreen.Pause))
            {
                FlowScreen target = PreviousScreen == FlowScreen.Pause ? FlowScreen.Pause : FlowScreen.MainMenu;
                PreviousScreen = FlowScreen.Controls;
                CurrentScreen = target;
                SelectedIndex = target == FlowScreen.MainMenu ? _mainMenuIndex : 2;
                return new FlowAction(FlowActionKind.Backed, FlowMenuSound.Back);
            }

            return new FlowAction(FlowActionKind.None);
        }

        private FlowAction HandleSettings(FlowCommand command)
        {
            if (command == FlowCommand.Up)
            {
                SelectedIndex = WrapIndex(SelectedIndex - 1, SettingsItems.Length);
                return new FlowAction(FlowActionKind.Moved, FlowMenuSound.Move);
            }

            if (command == FlowCommand.Down)
            {
                SelectedIndex = WrapIndex(SelectedIndex + 1, SettingsItems.Length);
                return new FlowAction(FlowActionKind.Moved, FlowMenuSound.Move);
            }

            if (command == FlowCommand.Left || command == FlowCommand.Right)
            {
                int delta = command == FlowCommand.Right ? 1 : -1;
                if (ApplySettingDelta(SelectedIndex, delta))
                {
                    return new FlowAction(FlowActionKind.SettingsChanged, FlowMenuSound.Move);
                }

                return new FlowAction(FlowActionKind.None);
            }

            if (command == FlowCommand.Confirm && (SelectedIndex == 3 || SelectedIndex == 4))
            {
                ApplySettingDelta(SelectedIndex, 1);
                return new FlowAction(FlowActionKind.SettingsChanged, FlowMenuSound.Confirm);
            }

            if (command == FlowCommand.Back)
            {
                Settings.Clamp();
                _storage?.Save(Settings.Clone());
                PreviousScreen = FlowScreen.Settings;
                CurrentScreen = FlowScreen.MainMenu;
                SelectedIndex = _mainMenuIndex;
                return new FlowAction(FlowActionKind.Backed, FlowMenuSound.Back);
            }

            return new FlowAction(FlowActionKind.None);
        }

        private FlowAction HandleQuitConfirm(FlowCommand command)
        {
            if (command == FlowCommand.Up ||
                command == FlowCommand.Down ||
                command == FlowCommand.Left ||
                command == FlowCommand.Right)
            {
                SelectedIndex = SelectedIndex == 0 ? 1 : 0;
                return new FlowAction(FlowActionKind.Moved, FlowMenuSound.Move);
            }

            if (command == FlowCommand.Back)
            {
                PreviousScreen = FlowScreen.QuitConfirm;
                CurrentScreen = FlowScreen.MainMenu;
                SelectedIndex = _mainMenuIndex;
                return new FlowAction(FlowActionKind.Backed, FlowMenuSound.Back);
            }

            if (command != FlowCommand.Confirm)
            {
                return new FlowAction(FlowActionKind.None);
            }

            if (SelectedIndex == 0)
            {
                return new FlowAction(FlowActionKind.QuitGame, FlowMenuSound.Confirm);
            }

            PreviousScreen = FlowScreen.QuitConfirm;
            CurrentScreen = FlowScreen.MainMenu;
            SelectedIndex = _mainMenuIndex;
            return new FlowAction(FlowActionKind.Backed, FlowMenuSound.Back);
        }

        private FlowAction StartMatch(FlowMatchConfig config)
        {
            ActiveMatch = config;
            PreviousScreen = CurrentScreen;
            CurrentScreen = FlowScreen.Playing;
            SelectedIndex = 0;
            return new FlowAction(FlowActionKind.StartMatch, FlowMenuSound.Confirm, config);
        }

        private FlowAction ReturnToMainMenu()
        {
            PreviousScreen = CurrentScreen;
            CurrentScreen = FlowScreen.MainMenu;
            _mainMenuIndex = 0;
            SelectedIndex = 0;
            return new FlowAction(FlowActionKind.ReturnToMainMenu, FlowMenuSound.Confirm);
        }

        private bool ApplySettingDelta(int index, int delta)
        {
            switch (index)
            {
                case 0:
                {
                    int next = GameSettingsData.ClampVolume(Settings.MasterVolume + delta);
                    if (next == Settings.MasterVolume)
                    {
                        return false;
                    }

                    Settings.MasterVolume = next;
                    return true;
                }
                case 1:
                {
                    int next = GameSettingsData.ClampVolume(Settings.SfxVolume + delta);
                    if (next == Settings.SfxVolume)
                    {
                        return false;
                    }

                    Settings.SfxVolume = next;
                    return true;
                }
                case 2:
                {
                    int next = GameSettingsData.ClampVolume(Settings.VoiceVolume + delta);
                    if (next == Settings.VoiceVolume)
                    {
                        return false;
                    }

                    Settings.VoiceVolume = next;
                    return true;
                }
                case 3:
                    Settings.ScreenShake = !Settings.ScreenShake;
                    return true;
                case 4:
                    Settings.Fullscreen = !Settings.Fullscreen;
                    return true;
                default:
                    return false;
            }
        }

        private static int WrapIndex(int value, int count)
        {
            if (count <= 0)
            {
                return 0;
            }

            int mod = value % count;
            return mod < 0 ? mod + count : mod;
        }

        private static string FormatVolumeBar(int value)
        {
            int clamped = GameSettingsData.ClampVolume(value);
            char[] bars = new char[GameSettingsData.MaxVolume];
            for (int i = 0; i < bars.Length; i++)
            {
                bars[i] = i < clamped ? '#' : '-';
            }

            return $"[{new string(bars)}] {clamped}";
        }
    }
}
