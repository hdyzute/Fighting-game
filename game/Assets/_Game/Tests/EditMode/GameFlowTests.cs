using GamePK.Flow;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class GameFlowTests
    {
        private sealed class FakeSettingsStorage : ISettingsStorage
        {
            public GameSettingsData SavedData { get; private set; }
            public int SaveCount { get; private set; }

            public GameSettingsData Load()
            {
                return SavedData != null ? SavedData.Clone() : new GameSettingsData();
            }

            public void Save(GameSettingsData settings)
            {
                SaveCount++;
                SavedData = settings != null ? settings.Clone() : null;
            }
        }

        // Test 1
        [Test]
        public void Title_ConfirmOrAnyCommand_EntersMainMenuOnVersusCpu()
        {
            GameFlow flowConfirm = new GameFlow();
            Assert.That(flowConfirm.CurrentScreen, Is.EqualTo(FlowScreen.Title));
            flowConfirm.HandleCommand(FlowCommand.Confirm);
            Assert.That(flowConfirm.CurrentScreen, Is.EqualTo(FlowScreen.MainMenu));
            Assert.That(flowConfirm.SelectedIndex, Is.EqualTo(0));
            Assert.That(GameFlow.MainMenuItems[flowConfirm.SelectedIndex], Is.EqualTo("VERSUS CPU"));

            GameFlow flowAny = new GameFlow();
            flowAny.HandleCommand(FlowCommand.AnyKey);
            Assert.That(flowAny.CurrentScreen, Is.EqualTo(FlowScreen.MainMenu));
            Assert.That(flowAny.SelectedIndex, Is.EqualTo(0));

            GameFlow flowDown = new GameFlow();
            flowDown.HandleCommand(FlowCommand.Down);
            Assert.That(flowDown.CurrentScreen, Is.EqualTo(FlowScreen.MainMenu));
            Assert.That(flowDown.SelectedIndex, Is.EqualTo(0));
        }

        // Test 2
        [Test]
        public void MainMenu_DownSixTimesWrapsToVersusCpu_UpFromTopWrapsToQuit()
        {
            GameFlow flow = new GameFlow();
            flow.HandleCommand(FlowCommand.Confirm);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.MainMenu));
            Assert.That(flow.SelectedIndex, Is.EqualTo(0));

            for (int i = 0; i < 6; i++)
            {
                flow.HandleCommand(FlowCommand.Down);
            }

            Assert.That(flow.SelectedIndex, Is.EqualTo(0));
            Assert.That(GameFlow.MainMenuItems[flow.SelectedIndex], Is.EqualTo("VERSUS CPU"));

            flow.HandleCommand(FlowCommand.Up);
            Assert.That(flow.SelectedIndex, Is.EqualTo(5));
            Assert.That(GameFlow.MainMenuItems[flow.SelectedIndex], Is.EqualTo("QUIT"));
        }

        // Test 3
        [Test]
        public void VersusCpu_DefaultsToNormal_DownAndConfirmStartsVersusHard()
        {
            GameFlow flow = new GameFlow();
            flow.HandleCommand(FlowCommand.Confirm); // Title -> MainMenu (VERSUS CPU)
            flow.HandleCommand(FlowCommand.Confirm); // MainMenu -> CpuSelect

            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.CpuSelect));
            Assert.That(flow.SelectedIndex, Is.EqualTo(1));
            Assert.That(GameFlow.CpuSelectItems[flow.SelectedIndex], Is.EqualTo("NORMAL"));

            flow.HandleCommand(FlowCommand.Down);
            Assert.That(flow.SelectedIndex, Is.EqualTo(2));
            Assert.That(GameFlow.CpuSelectItems[flow.SelectedIndex], Is.EqualTo("HARD"));

            FlowAction action = flow.HandleCommand(FlowCommand.Confirm);
            Assert.That(action.Kind, Is.EqualTo(FlowActionKind.StartMatch));
            Assert.That(action.MatchConfig.IsTraining, Is.False);
            Assert.That(action.MatchConfig.Opponent, Is.EqualTo(FlowOpponentKind.CpuHard));
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Playing));
        }

        // Test 4
        [Test]
        public void CpuSelect_Back_ReturnsToMainMenuKeepingVersusCpuSelected()
        {
            GameFlow flow = new GameFlow();
            flow.HandleCommand(FlowCommand.Confirm); // Title -> MainMenu
            flow.HandleCommand(FlowCommand.Confirm); // MainMenu -> CpuSelect
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.CpuSelect));

            flow.HandleCommand(FlowCommand.Back);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.MainMenu));
            Assert.That(flow.SelectedIndex, Is.EqualTo(0));
            Assert.That(GameFlow.MainMenuItems[flow.SelectedIndex], Is.EqualTo("VERSUS CPU"));
        }

        // Test 5
        [Test]
        public void VersusPlayerAndTraining_StartMatchesWithExpectedRulesAndOpponent()
        {
            GameFlow pvpFlow = new GameFlow();
            pvpFlow.HandleCommand(FlowCommand.Confirm); // MainMenu
            pvpFlow.HandleCommand(FlowCommand.Down); // VERSUS PLAYER
            FlowAction pvpAction = pvpFlow.HandleCommand(FlowCommand.Confirm);
            Assert.That(pvpAction.Kind, Is.EqualTo(FlowActionKind.StartMatch));
            Assert.That(pvpAction.MatchConfig.IsTraining, Is.False);
            Assert.That(pvpAction.MatchConfig.Opponent, Is.EqualTo(FlowOpponentKind.Human));

            GameFlow trainFlow = new GameFlow();
            trainFlow.HandleCommand(FlowCommand.Confirm); // MainMenu
            trainFlow.HandleCommand(FlowCommand.Down); // VERSUS PLAYER
            trainFlow.HandleCommand(FlowCommand.Down); // TRAINING
            FlowAction trainAction = trainFlow.HandleCommand(FlowCommand.Confirm);
            Assert.That(trainAction.Kind, Is.EqualTo(FlowActionKind.StartMatch));
            Assert.That(trainAction.MatchConfig.IsTraining, Is.True);
            Assert.That(trainAction.MatchConfig.Opponent, Is.EqualTo(FlowOpponentKind.Dummy));
        }

        // Test 6
        [Test]
        public void Playing_PauseToggleBackRestartAndMainMenu_WorkAsExpected()
        {
            GameFlow flow = new GameFlow();
            flow.EnterPlayingDirectly(new FlowMatchConfig(false, FlowOpponentKind.CpuNormal));

            // Pause mở Tạm dừng, Pause lần nữa đóng.
            flow.HandleCommand(FlowCommand.Pause);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Pause));
            Assert.That(flow.SelectedIndex, Is.EqualTo(0));

            flow.HandleCommand(FlowCommand.Pause);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Playing));

            // Pause mở lại, Back cũng đóng.
            flow.HandleCommand(FlowCommand.Pause);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Pause));
            flow.HandleCommand(FlowCommand.Back);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Playing));

            // RESTART báo đặt lại trận.
            flow.HandleCommand(FlowCommand.Pause);
            flow.HandleCommand(FlowCommand.Down); // RESTART
            FlowAction restartAction = flow.HandleCommand(FlowCommand.Confirm);
            Assert.That(restartAction.Kind, Is.EqualTo(FlowActionKind.RestartMatch));
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Playing));

            // MAIN MENU về Menu chính.
            flow.HandleCommand(FlowCommand.Pause);
            flow.HandleCommand(FlowCommand.Down); // RESTART
            flow.HandleCommand(FlowCommand.Down); // CONTROLS
            flow.HandleCommand(FlowCommand.Down); // MAIN MENU
            FlowAction menuAction = flow.HandleCommand(FlowCommand.Confirm);
            Assert.That(menuAction.Kind, Is.EqualTo(FlowActionKind.ReturnToMainMenu));
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.MainMenu));
        }

        // Test 7
        [Test]
        public void PauseToControlsAndBack_ReturnsToPauseNotMainMenu()
        {
            GameFlow flow = new GameFlow();
            flow.EnterPlayingDirectly(new FlowMatchConfig(false, FlowOpponentKind.CpuNormal));

            flow.HandleCommand(FlowCommand.Pause);
            flow.HandleCommand(FlowCommand.Down); // RESTART
            flow.HandleCommand(FlowCommand.Down); // CONTROLS
            flow.HandleCommand(FlowCommand.Confirm);

            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Controls));

            flow.HandleCommand(FlowCommand.Back);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Pause));
        }

        // Test 8
        [Test]
        public void Results_VersusCpuP1WinShowsYouWin_RematchAndMainMenuWork()
        {
            GameFlow flow = new GameFlow();
            flow.EnterPlayingDirectly(new FlowMatchConfig(false, FlowOpponentKind.CpuHard));

            flow.NotifyMatchEnded(FlowMatchWinner.Player1, p1Rounds: 2, p2Rounds: 1);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Results));
            Assert.That(flow.LastResult.Headline, Is.EqualTo("YOU WIN"));
            Assert.That(flow.LastResult.ScoreText, Is.EqualTo("ROUNDS  2 - 1"));
            Assert.That(flow.SelectedIndex, Is.EqualTo(0)); // REMATCH

            FlowAction rematch = flow.HandleCommand(FlowCommand.Confirm);
            Assert.That(rematch.Kind, Is.EqualTo(FlowActionKind.RestartMatch));
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Playing));

            flow.NotifyMatchEnded(FlowMatchWinner.Player2, p1Rounds: 0, p2Rounds: 2);
            Assert.That(flow.LastResult.Headline, Is.EqualTo("YOU LOSE"));

            flow.HandleCommand(FlowCommand.Down); // MAIN MENU
            FlowAction backToMenu = flow.HandleCommand(FlowCommand.Confirm);
            Assert.That(backToMenu.Kind, Is.EqualTo(FlowActionKind.ReturnToMainMenu));
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.MainMenu));
        }

        // Test 9
        [Test]
        public void Settings_ClampsVolumes0To10_SavesOnBackAndPersistsAcrossNewGameFlow()
        {
            FakeSettingsStorage storage = new FakeSettingsStorage();
            GameFlow flow = new GameFlow(storage);
            flow.HandleCommand(FlowCommand.Confirm); // MainMenu
            for (int i = 0; i < 4; i++)
            {
                flow.HandleCommand(FlowCommand.Down); // SETTINGS
            }

            flow.HandleCommand(FlowCommand.Confirm);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Settings));

            // MasterVolume mặc định 10: bấm Right nhiều lần không vượt quá 10.
            for (int i = 0; i < 5; i++)
            {
                flow.HandleCommand(FlowCommand.Right);
            }

            Assert.That(flow.Settings.MasterVolume, Is.EqualTo(10));

            // Bấm Left 15 lần không xuống dưới 0.
            for (int i = 0; i < 15; i++)
            {
                flow.HandleCommand(FlowCommand.Left);
            }

            Assert.That(flow.Settings.MasterVolume, Is.EqualTo(0));

            // Tăng lên 6 cho MasterVolume.
            for (int i = 0; i < 6; i++)
            {
                flow.HandleCommand(FlowCommand.Right);
            }

            Assert.That(flow.Settings.MasterVolume, Is.EqualTo(6));

            // Đổi SFX = 7, Voice = 4, ScreenShake = false, Fullscreen = true.
            flow.HandleCommand(FlowCommand.Down); // SFX
            flow.HandleCommand(FlowCommand.Left);
            flow.HandleCommand(FlowCommand.Left);
            flow.HandleCommand(FlowCommand.Left); // 7

            flow.HandleCommand(FlowCommand.Down); // Voice
            for (int i = 0; i < 6; i++)
            {
                flow.HandleCommand(FlowCommand.Left); // 4
            }

            flow.HandleCommand(FlowCommand.Down); // ScreenShake
            flow.HandleCommand(FlowCommand.Right); // false

            flow.HandleCommand(FlowCommand.Down); // Fullscreen
            flow.HandleCommand(FlowCommand.Right); // true

            flow.HandleCommand(FlowCommand.Back);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.MainMenu));
            Assert.That(storage.SaveCount, Is.EqualTo(1));

            // Mở lại game với cùng storage: giá trị còn nguyên.
            GameFlow reloaded = new GameFlow(storage);
            Assert.That(reloaded.Settings.MasterVolume, Is.EqualTo(6));
            Assert.That(reloaded.Settings.SfxVolume, Is.EqualTo(7));
            Assert.That(reloaded.Settings.VoiceVolume, Is.EqualTo(4));
            Assert.That(reloaded.Settings.ScreenShake, Is.False);
            Assert.That(reloaded.Settings.Fullscreen, Is.True);
        }

        // Test 10
        [Test]
        public void QuitConfirm_DefaultsToNo_ConfirmReturnsToMenu_YesReportsQuitGame()
        {
            GameFlow flow = new GameFlow();
            flow.HandleCommand(FlowCommand.Confirm); // MainMenu
            flow.HandleCommand(FlowCommand.Up); // QUIT
            flow.HandleCommand(FlowCommand.Confirm); // QuitConfirm

            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.QuitConfirm));
            Assert.That(flow.SelectedIndex, Is.EqualTo(1)); // NO
            Assert.That(GameFlow.QuitConfirmItems[flow.SelectedIndex], Is.EqualTo("NO"));

            FlowAction noAction = flow.HandleCommand(FlowCommand.Confirm);
            Assert.That(noAction.Kind, Is.Not.EqualTo(FlowActionKind.QuitGame));
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.MainMenu));

            // Mở lại QUIT và chọn YES.
            flow.HandleCommand(FlowCommand.Confirm); // QuitConfirm
            flow.HandleCommand(FlowCommand.Up); // YES
            Assert.That(flow.SelectedIndex, Is.EqualTo(0));

            FlowAction yesAction = flow.HandleCommand(FlowCommand.Confirm);
            Assert.That(yesAction.Kind, Is.EqualTo(FlowActionKind.QuitGame));
        }

        // Test 11
        [Test]
        public void PauseAndResults_ReportMatchMustNotTick()
        {
            GameFlow flow = new GameFlow();
            Assert.That(flow.ShouldTickMatch, Is.False);

            flow.EnterPlayingDirectly(new FlowMatchConfig(false, FlowOpponentKind.CpuNormal));
            Assert.That(flow.ShouldTickMatch, Is.True);

            flow.HandleCommand(FlowCommand.Pause);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Pause));
            Assert.That(flow.ShouldTickMatch, Is.False);

            // Vào Controls từ Pause cũng không chạy tick.
            flow.HandleCommand(FlowCommand.Down);
            flow.HandleCommand(FlowCommand.Down);
            flow.HandleCommand(FlowCommand.Confirm);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Controls));
            Assert.That(flow.ShouldTickMatch, Is.False);

            flow.HandleCommand(FlowCommand.Back); // Pause
            flow.HandleCommand(FlowCommand.Back); // Playing
            Assert.That(flow.ShouldTickMatch, Is.True);

            flow.NotifyMatchEnded(FlowMatchWinner.Player1, p1Rounds: 2, p2Rounds: 0);
            Assert.That(flow.CurrentScreen, Is.EqualTo(FlowScreen.Results));
            Assert.That(flow.ShouldTickMatch, Is.False);
        }
    }
}
