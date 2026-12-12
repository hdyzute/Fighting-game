using System.Collections;
using GamePK.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace GamePK.Runtime
{
    public sealed class MenuController : MonoBehaviour
    {
        private const string SelectedClass = "menu-item--selected";
        private const string SettingRowSelectedClass = "settings-row--selected";
        private const string SettingNameSelectedClass = "settings-name--selected";
        private const string SettingValSelectedClass = "settings-value--selected";

        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private MenuAudioPlayer menuAudio;

        private readonly MenuInputReader _input = new MenuInputReader();

        private VisualElement _titleScreen;
        private VisualElement _mainScreen;
        private VisualElement _cpuScreen;
        private VisualElement _controlsScreen;
        private VisualElement _settingsScreen;
        private VisualElement _quitScreen;
        private VisualElement _fadeOverlay;
        private Label _titlePrompt;

        private Label[] _mainLabels;
        private Label[] _cpuLabels;
        private Label[] _quitLabels;
        private VisualElement[] _settingRows;
        private Label[] _settingNames;
        private Label[] _settingValues;

        private bool _bound;
        private FlowScreen _renderedScreen;
        private float _panelFadeElapsed;
        private float _sceneFadeInRemaining;
        private bool _transitioningOut;
        private float _sceneFadeOutElapsed;
        private string _pendingSceneName;
        private float _blinkElapsed;

        private void Awake()
        {
            GameSession.EnsureInitialized();
            GameSession.MarkLaunchedFromMenu();

            if (uiDocument == null)
            {
                uiDocument = GetComponent<UIDocument>();
            }

            if (menuAudio == null)
            {
                menuAudio = GetComponent<MenuAudioPlayer>() ?? gameObject.AddComponent<MenuAudioPlayer>();
            }

            if (GameSession.ConsumeSceneFadeIn())
            {
                _sceneFadeInRemaining = GameSession.FadeDurationSeconds;
            }
        }

        private void OnEnable()
        {
            _input.Reset();
            TryBind();
            RefreshView(forceFade: false);
            if (AutoCaptureSession.IsEnabled && !AutoCaptureSession.TitleCaptured)
            {
                StartCoroutine(CaptureTitleAndLaunchArena());
            }
        }

        private IEnumerator CaptureTitleAndLaunchArena()
        {
            // Chờ màn Tiêu đề hiện rõ hoàn toàn (qua 0,2s fade-in) rồi chụp 01_tieu_de.png.
            for (int i = 0; i < 16; i++)
            {
                yield return null;
            }

            if (_titlePrompt != null)
            {
                _titlePrompt.style.opacity = 1f;
            }

            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                AutoCaptureSession.SavePng("01_tieu_de.png", tex);
            }
            finally
            {
                Destroy(tex);
            }

            AutoCaptureSession.TitleCaptured = true;
            GameSession.Flow.EnterPlayingDirectly(new FlowMatchConfig(true, FlowOpponentKind.Dummy));
            SceneManager.LoadScene(GameSession.ArenaSceneName);
        }

        private void Update()
        {
            if (!TryBind())
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            UpdateFadeOverlays(dt);
            UpdateTitleBlink(dt);

            if (_transitioningOut)
            {
                return;
            }

            GameFlow flow = GameSession.Flow;
            FlowCommand command = _input.Poll(dt, acceptAnyKey: flow.CurrentScreen == FlowScreen.Title);
            if (command == FlowCommand.None)
            {
                return;
            }

            FlowScreen beforeScreen = flow.CurrentScreen;
            FlowAction action = flow.HandleCommand(command);
            menuAudio.Play(action.Sound);

            switch (action.Kind)
            {
                case FlowActionKind.StartMatch:
                    BeginSceneTransition(GameSession.ArenaSceneName);
                    return;
                case FlowActionKind.SettingsChanged:
                    GameSession.ApplyGlobalSettings(flow.Settings);
                    break;
                case FlowActionKind.QuitGame:
                    QuitApplication();
                    return;
            }

            RefreshView(forceFade: flow.CurrentScreen != beforeScreen);
        }

        private bool TryBind()
        {
            if (_bound && _titleScreen != null)
            {
                return true;
            }

            if (uiDocument == null || uiDocument.rootVisualElement == null)
            {
                return false;
            }

            VisualElement root = uiDocument.rootVisualElement;
            _titleScreen = root.Q<VisualElement>("screen-title");
            _mainScreen = root.Q<VisualElement>("screen-main");
            _cpuScreen = root.Q<VisualElement>("screen-cpu");
            _controlsScreen = root.Q<VisualElement>("screen-controls");
            _settingsScreen = root.Q<VisualElement>("screen-settings");
            _quitScreen = root.Q<VisualElement>("screen-quit");
            _fadeOverlay = root.Q<VisualElement>("fade-overlay");
            _titlePrompt = root.Q<Label>("title-prompt");

            _mainLabels = QueryLabels(root, "main-item-", GameFlow.MainMenuItems.Length);
            _cpuLabels = QueryLabels(root, "cpu-item-", GameFlow.CpuSelectItems.Length);
            _quitLabels = QueryLabels(root, "quit-item-", GameFlow.QuitConfirmItems.Length);

            int settingCount = GameFlow.SettingsItems.Length;
            _settingRows = new VisualElement[settingCount];
            _settingNames = new Label[settingCount];
            _settingValues = new Label[settingCount];
            for (int i = 0; i < settingCount; i++)
            {
                _settingRows[i] = root.Q<VisualElement>($"setting-row-{i}");
                _settingNames[i] = root.Q<Label>($"setting-name-{i}");
                _settingValues[i] = root.Q<Label>($"setting-val-{i}");
            }

            ControlsViewBuilder.Populate(root);
            _bound = _titleScreen != null && _mainScreen != null && _fadeOverlay != null;
            return _bound;
        }

        private void RefreshView(bool forceFade)
        {
            if (!_bound)
            {
                return;
            }

            GameFlow flow = GameSession.Flow;
            FlowScreen screen = flow.CurrentScreen;

            SetPanelVisible(_titleScreen, screen == FlowScreen.Title);
            SetPanelVisible(_mainScreen, screen == FlowScreen.MainMenu);
            SetPanelVisible(_cpuScreen, screen == FlowScreen.CpuSelect);
            SetPanelVisible(_controlsScreen, screen == FlowScreen.Controls);
            SetPanelVisible(_settingsScreen, screen == FlowScreen.Settings);
            SetPanelVisible(_quitScreen, screen == FlowScreen.QuitConfirm);

            if (screen == FlowScreen.MainMenu)
            {
                UpdateMenuLabels(_mainLabels, GameFlow.MainMenuItems, flow.SelectedIndex);
            }
            else if (screen == FlowScreen.CpuSelect)
            {
                UpdateMenuLabels(_cpuLabels, GameFlow.CpuSelectItems, flow.SelectedIndex);
            }
            else if (screen == FlowScreen.QuitConfirm)
            {
                UpdateMenuLabels(_quitLabels, GameFlow.QuitConfirmItems, flow.SelectedIndex);
            }
            else if (screen == FlowScreen.Settings)
            {
                UpdateSettingsLabels(flow);
            }

            if (forceFade || screen != _renderedScreen)
            {
                _renderedScreen = screen;
                _panelFadeElapsed = 0f;
            }
        }

        private void UpdateFadeOverlays(float dt)
        {
            if (_panelFadeElapsed < GameSession.FadeDurationSeconds)
            {
                _panelFadeElapsed = Mathf.Min(GameSession.FadeDurationSeconds, _panelFadeElapsed + dt);
                float alpha = Mathf.Clamp01(_panelFadeElapsed / GameSession.FadeDurationSeconds);
                VisualElement activePanel = GetActivePanel(GameSession.Flow.CurrentScreen);
                if (activePanel != null)
                {
                    activePanel.style.opacity = alpha;
                }
            }

            if (_transitioningOut)
            {
                _sceneFadeOutElapsed += dt;
                float alpha = Mathf.Clamp01(_sceneFadeOutElapsed / GameSession.FadeDurationSeconds);
                _fadeOverlay.style.opacity = alpha;
                _fadeOverlay.style.display = DisplayStyle.Flex;
                if (_sceneFadeOutElapsed >= GameSession.FadeDurationSeconds)
                {
                    SceneManager.LoadScene(_pendingSceneName);
                }

                return;
            }

            if (_sceneFadeInRemaining > 0f)
            {
                _sceneFadeInRemaining = Mathf.Max(0f, _sceneFadeInRemaining - dt);
                float alpha = Mathf.Clamp01(_sceneFadeInRemaining / GameSession.FadeDurationSeconds);
                _fadeOverlay.style.opacity = alpha;
                _fadeOverlay.style.display = alpha > 0.001f ? DisplayStyle.Flex : DisplayStyle.None;
            }
            else
            {
                _fadeOverlay.style.opacity = 0f;
                _fadeOverlay.style.display = DisplayStyle.None;
            }
        }

        private void UpdateTitleBlink(float dt)
        {
            if (_titlePrompt == null || GameSession.Flow.CurrentScreen != FlowScreen.Title)
            {
                return;
            }

            _blinkElapsed += dt;
            float pulse = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(_blinkElapsed * 4.5f));
            _titlePrompt.style.opacity = pulse;
        }

        private void BeginSceneTransition(string sceneName)
        {
            _transitioningOut = true;
            _sceneFadeOutElapsed = 0f;
            _pendingSceneName = sceneName;
            GameSession.MarkPendingSceneFadeIn();
        }

        private VisualElement GetActivePanel(FlowScreen screen)
        {
            switch (screen)
            {
                case FlowScreen.Title:
                    return _titleScreen;
                case FlowScreen.MainMenu:
                    return _mainScreen;
                case FlowScreen.CpuSelect:
                    return _cpuScreen;
                case FlowScreen.Controls:
                    return _controlsScreen;
                case FlowScreen.Settings:
                    return _settingsScreen;
                case FlowScreen.QuitConfirm:
                    return _quitScreen;
                default:
                    return null;
            }
        }

        private void UpdateSettingsLabels(GameFlow flow)
        {
            for (int i = 0; i < GameFlow.SettingsItems.Length; i++)
            {
                bool selected = i == flow.SelectedIndex;
                string label = GameFlow.SettingsItems[i];
                if (_settingNames[i] != null)
                {
                    _settingNames[i].text = selected ? $"> {label}" : label;
                    _settingNames[i].EnableInClassList(SettingNameSelectedClass, selected);
                }

                if (_settingValues[i] != null)
                {
                    _settingValues[i].text = flow.GetSettingValueText(i);
                    _settingValues[i].EnableInClassList(SettingValSelectedClass, selected);
                }

                if (_settingRows[i] != null)
                {
                    _settingRows[i].EnableInClassList(SettingRowSelectedClass, selected);
                }
            }
        }

        private static void UpdateMenuLabels(Label[] labels, string[] texts, int selectedIndex)
        {
            for (int i = 0; i < labels.Length && i < texts.Length; i++)
            {
                Label label = labels[i];
                if (label == null)
                {
                    continue;
                }

                bool selected = i == selectedIndex;
                label.text = selected ? $"> {texts[i]}" : texts[i];
                label.EnableInClassList(SelectedClass, selected);
            }
        }

        private static Label[] QueryLabels(VisualElement root, string prefix, int count)
        {
            Label[] labels = new Label[count];
            for (int i = 0; i < count; i++)
            {
                labels[i] = root.Q<Label>($"{prefix}{i}");
            }

            return labels;
        }

        private static void SetPanelVisible(VisualElement panel, bool visible)
        {
            if (panel != null)
            {
                panel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
