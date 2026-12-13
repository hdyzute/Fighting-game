using System;

namespace GamePK.Flow
{
    public sealed partial class GameFlow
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

        private static int WrapIndex(int value, int count)
        {
            if (count <= 0)
            {
                return 0;
            }

            int mod = value % count;
            return mod < 0 ? mod + count : mod;
        }
    }
}
