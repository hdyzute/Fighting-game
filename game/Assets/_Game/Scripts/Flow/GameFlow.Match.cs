namespace GamePK.Flow
{
    public sealed partial class GameFlow
    {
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
    }
}
