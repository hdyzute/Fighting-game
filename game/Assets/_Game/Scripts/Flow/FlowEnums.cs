namespace GamePK.Flow
{
    public enum FlowScreen
    {
        Title = 0,
        MainMenu = 1,
        CpuSelect = 2,
        Playing = 3,
        Pause = 4,
        Results = 5,
        Controls = 6,
        Settings = 7,
        QuitConfirm = 8
    }

    public enum FlowCommand
    {
        None = 0,
        Up = 1,
        Down = 2,
        Left = 3,
        Right = 4,
        Confirm = 5,
        Back = 6,
        Pause = 7,
        AnyKey = 8
    }

    public enum FlowOpponentKind
    {
        Human = 0,
        CpuEasy = 1,
        CpuNormal = 2,
        CpuHard = 3,
        Dummy = 4
    }

    public enum FlowMatchWinner
    {
        Draw = 0,
        Player1 = 1,
        Player2 = 2
    }

    public enum FlowActionKind
    {
        None = 0,
        Moved = 1,
        Confirmed = 2,
        Backed = 3,
        StartMatch = 4,
        RestartMatch = 5,
        ReturnToMainMenu = 6,
        SettingsChanged = 7,
        QuitGame = 8
    }

    public enum FlowMenuSound
    {
        None = 0,
        Move = 1,
        Confirm = 2,
        Back = 3
    }
}
