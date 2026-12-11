using GamePK.Combat;
using GamePK.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace GamePK.Runtime
{
    public sealed class ArenaMenuOverlay : MonoBehaviour
    {
        private const string SelectedClass = "overlay-menu-item--selected";

        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private MenuAudioPlayer menuAudio;

        private readonly MenuInputReader _input = new MenuInputReader();
        private MatchRunner _runner;

        private VisualElement _backdrop;
        private VisualElement _pausePanel;
        private VisualElement _resultsPanel;
        private VisualElement _controlsPanel;
        private VisualElement _fadeOverlay;
        private Label _resultsHeadline;
        private Label _resultsScore;
        private Label[] _pauseLabels;
        private Label[] _resultsLabels;

        private bool _bound;
        private FlowScreen _renderedScreen = FlowScreen.Playing;
        private float _panelFadeElapsed;
        private float _sceneFadeInRemaining;
        private bool _transitioningOut;
        private float _sceneFadeOutElapsed;

        private void Awake()
        {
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
        }

        public void Bind(MatchRunner runner)
        {
            _runner = runner;
            _input.Reset();
            TryBind();
            RefreshView(forceFade: false);
        }

        public void OnMatchEnded(MatchState state)
        {
            if (state == null)
            {
                return;
            }

            FlowMatchWinner winner = GameSession.ToFlowWinner(state.MatchWinner);
            GameSession.Flow.NotifyMatchEnded(winner, state.P1RoundWins, state.P2RoundWins);
            _input.Reset();
            TryBind();
            RefreshView(forceFade: true);
        }

        public bool TickOverlay(float rawDeltaTime)
        {
            TryBind();
            UpdateFades(rawDeltaTime);

            if (_transitioningOut)
            {
                return true;
            }

            GameFlow flow = GameSession.Flow;

            if (flow.ShouldTickMatch)
            {
                if (_input.WasPauseJustPressed())
                {
                    FlowAction pauseAction = flow.HandleCommand(FlowCommand.Pause);
                    menuAudio.Play(pauseAction.Sound);
                    _input.Reset();
                    RefreshView(forceFade: true);
                    return true;
                }

                if (_renderedScreen != FlowScreen.Playing)
                {
                    RefreshView(forceFade: false);
                }

                return false;
            }

            FlowCommand command = _input.Poll(rawDeltaTime, acceptAnyKey: false);
            if (command != FlowCommand.None)
            {
                FlowScreen beforeScreen = flow.CurrentScreen;
                FlowAction action = flow.HandleCommand(command);
                menuAudio.Play(action.Sound);

                if (action.Kind == FlowActionKind.RestartMatch)
                {
                    _input.Reset();
                    RefreshView(forceFade: false);
                    _runner?.RestartFromOverlay();
                    return true;
                }

                if (action.Kind == FlowActionKind.ReturnToMainMenu)
                {
                    BeginReturnToMenu();
                    return true;
                }

                RefreshView(forceFade: flow.CurrentScreen != beforeScreen);
            }

            return !flow.ShouldTickMatch;
        }

        private bool TryBind()
        {
            if (_bound && _backdrop != null)
            {
                return true;
            }

            if (uiDocument == null || uiDocument.rootVisualElement == null)
            {
                return false;
            }

            VisualElement root = uiDocument.rootVisualElement;
            _backdrop = root.Q<VisualElement>("overlay-backdrop");
            _pausePanel = root.Q<VisualElement>("panel-pause");
            _resultsPanel = root.Q<VisualElement>("panel-results");
            _controlsPanel = root.Q<VisualElement>("panel-controls");
            _fadeOverlay = root.Q<VisualElement>("fade-overlay");
            _resultsHeadline = root.Q<Label>("results-headline");
            _resultsScore = root.Q<Label>("results-score");

            _pauseLabels = QueryLabels(root, "pause-item-", GameFlow.PauseItems.Length);
            _resultsLabels = QueryLabels(root, "results-item-", GameFlow.ResultsItems.Length);

            ControlsViewBuilder.Populate(root);
            _bound = _backdrop != null && _pausePanel != null && _resultsPanel != null && _fadeOverlay != null;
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
            bool showOverlay = screen == FlowScreen.Pause ||
                               screen == FlowScreen.Results ||
                               screen == FlowScreen.Controls;

            _backdrop.style.display = showOverlay ? DisplayStyle.Flex : DisplayStyle.None;
            SetPanelVisible(_pausePanel, screen == FlowScreen.Pause);
            SetPanelVisible(_resultsPanel, screen == FlowScreen.Results);
            SetPanelVisible(_controlsPanel, screen == FlowScreen.Controls);

            if (screen == FlowScreen.Pause)
            {
                UpdateMenuLabels(_pauseLabels, GameFlow.PauseItems, flow.SelectedIndex);
            }
            else if (screen == FlowScreen.Results)
            {
                if (_resultsHeadline != null)
                {
                    _resultsHeadline.text = flow.LastResult.Headline;
                }

                if (_resultsScore != null)
                {
                    _resultsScore.text = flow.LastResult.ScoreText;
                }

                UpdateMenuLabels(_resultsLabels, GameFlow.ResultsItems, flow.SelectedIndex);
            }

            if (forceFade || screen != _renderedScreen)
            {
                _renderedScreen = screen;
                _panelFadeElapsed = 0f;
            }
        }

        private void UpdateFades(float dt)
        {
            if (!_bound)
            {
                return;
            }

            if (_panelFadeElapsed < GameSession.FadeDurationSeconds)
            {
                _panelFadeElapsed = Mathf.Min(GameSession.FadeDurationSeconds, _panelFadeElapsed + dt);
                float alpha = Mathf.Clamp01(_panelFadeElapsed / GameSession.FadeDurationSeconds);
                if (_backdrop.style.display == DisplayStyle.Flex)
                {
                    _backdrop.style.opacity = alpha;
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
                    SceneManager.LoadScene(GameSession.MenuSceneName);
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

        private void BeginReturnToMenu()
        {
            _transitioningOut = true;
            _sceneFadeOutElapsed = 0f;
            GameSession.MarkPendingSceneFadeIn();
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
    }
}
