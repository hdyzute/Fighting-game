namespace GamePK.Flow
{
    public sealed partial class GameFlow
    {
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
