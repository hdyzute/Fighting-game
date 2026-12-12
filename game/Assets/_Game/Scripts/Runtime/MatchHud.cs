using GamePK.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace GamePK.Runtime
{
    public sealed class MatchHud : MonoBehaviour
    {
        private const float DamageTrailHoldSeconds = 0.5f;
        private const float DamageTrailShrinkSpeed = 0.55f;

        private static readonly Color HealthyBarColor = new Color(0.18f, 0.83f, 0.42f, 1f);
        private static readonly Color LowHealthDarkRed = new Color(0.76f, 0.06f, 0.06f, 1f);
        private static readonly Color LowHealthBrightRed = new Color(1.0f, 0.36f, 0.28f, 1f);

        [SerializeField] private UIDocument uiDocument;

        private readonly TrainingHud _trainingHud = new TrainingHud();
        private readonly MeterHud _meterHud = new MeterHud();
        private readonly MatchHudAnnouncement _announcement = new MatchHudAnnouncement();
        private readonly MatchHudComboDisplay _comboDisplay = new MatchHudComboDisplay();

        private VisualElement _hudRoot;
        private VisualElement _p1HealthFill;
        private VisualElement _p1DamageFill;
        private VisualElement _p2HealthFill;
        private VisualElement _p2DamageFill;
        private VisualElement _p1Round1;
        private VisualElement _p1Round2;
        private VisualElement _p2Round1;
        private VisualElement _p2Round2;
        private Label _timerLabel;
        private Label _p2CpuLabel;

        private float _p1LastRatio = 1f;
        private float _p2LastRatio = 1f;
        private float _p1TrailRatio = 1f;
        private float _p2TrailRatio = 1f;
        private float _p1TrailHold;
        private float _p2TrailHold;
        private bool _hideTrainingForCapture;
        private bool _bound;

        private void OnEnable()
        {
            TryBindVisualTree();
        }

        public void SetHideTrainingForCapture(bool hide)
        {
            _hideTrainingForCapture = hide;
        }

        public void ResetHud(MatchState state, MatchRules rules, TrainingSession training = null, string p2OpponentLabel = null)
        {
            TryBindVisualTree();

            _p1LastRatio = GetHealthRatio(state.P1.Health);
            _p2LastRatio = GetHealthRatio(state.P2.Health);
            _p1TrailRatio = _p1LastRatio;
            _p2TrailRatio = _p2LastRatio;
            _p1TrailHold = 0f;
            _p2TrailHold = 0f;

            _announcement.Hide();
            _comboDisplay.ResetAll();
            ApplyBarsAndHeader(state, rules);
            ApplyCpuLabel(p2OpponentLabel);
            _meterHud.Update(state);
            UpdateTrainingOverlay(rules, training);
        }

        public void HandleEvent(CombatEvent ev, MatchState state, MatchRules rules)
        {
            TryBindVisualTree();

            switch (ev.Type)
            {
                case CombatEventType.RoundStart:
                {
                    _p1LastRatio = 1f;
                    _p2LastRatio = 1f;
                    _p1TrailRatio = 1f;
                    _p2TrailRatio = 1f;
                    _p1TrailHold = 0f;
                    _p2TrailHold = 0f;
                    _comboDisplay.ResetCombosOnly();

                    bool isFinal = rules != null &&
                                   rules.RoundsToWin > 1 &&
                                   state.P1RoundWins >= rules.RoundsToWin - 1 &&
                                   state.P2RoundWins >= rules.RoundsToWin - 1;
                    string title = isFinal ? "FINAL ROUND" : $"ROUND {ev.RoundNumber}";
                    _announcement.Show(title, null, HudAnnouncementKind.Round, 0f);
                    break;
                }

                case CombatEventType.Fight:
                    _announcement.Show("FIGHT!", null, HudAnnouncementKind.Fight, 0.75f);
                    break;

                case CombatEventType.KO:
                    _announcement.Show(ev.Player == 0 ? "DOUBLE K.O." : "K.O.", null, HudAnnouncementKind.KO, 0f);
                    break;

                case CombatEventType.TimeOver:
                    _announcement.Show("TIME", null, HudAnnouncementKind.KO, 0f);
                    break;

                case CombatEventType.MatchWon:
                    _announcement.Hide();
                    break;

                case CombatEventType.ThrowTech:
                    _comboDisplay.ShowTech(ev.Player);
                    break;
            }
        }

        public void UpdateHud(MatchState state, MatchRules rules, float rawDeltaTime, TrainingSession training = null, string p2OpponentLabel = null)
        {
            if (state == null || !TryBindVisualTree()) return;

            if (rules != null && rules.IsTraining && state.Phase == MatchPhase.Fighting && _announcement.IsVisible)
            {
                _announcement.Hide();
            }

            float p1Ratio = GetHealthRatio(state.P1.Health);
            float p2Ratio = GetHealthRatio(state.P2.Health);
            UpdateDamageTrail(p1Ratio, ref _p1LastRatio, ref _p1TrailRatio, ref _p1TrailHold, rawDeltaTime);
            UpdateDamageTrail(p2Ratio, ref _p2LastRatio, ref _p2TrailRatio, ref _p2TrailHold, rawDeltaTime);

            ApplyBarsAndHeader(state, rules);
            ApplyCpuLabel(p2OpponentLabel);
            _comboDisplay.Update(state, rawDeltaTime);
            _announcement.Update(rawDeltaTime);
            _meterHud.Update(state);
            UpdateTrainingOverlay(rules, training);
        }

        private void UpdateTrainingOverlay(MatchRules rules, TrainingSession training)
        {
            bool showTraining = rules != null && rules.IsTraining && !_hideTrainingForCapture;
            _hudRoot?.EnableInClassList("hud-root--training", showTraining);
            _trainingHud.Update(showTraining ? rules : MatchRules.Versus, showTraining ? training : null);
        }

        private bool TryBindVisualTree()
        {
            if (_bound && _p1HealthFill != null) return true;

            if (uiDocument == null) uiDocument = GetComponent<UIDocument>();
            if (uiDocument == null || uiDocument.rootVisualElement == null) return false;

            VisualElement root = uiDocument.rootVisualElement;
            _hudRoot = root.Q<VisualElement>("hud-root");
            _p1HealthFill = root.Q<VisualElement>("p1-health-fill");
            _p1DamageFill = root.Q<VisualElement>("p1-damage-fill");
            _p2HealthFill = root.Q<VisualElement>("p2-health-fill");
            _p2DamageFill = root.Q<VisualElement>("p2-damage-fill");
            _p1Round1 = root.Q<VisualElement>("p1-round-1");
            _p1Round2 = root.Q<VisualElement>("p1-round-2");
            _p2Round1 = root.Q<VisualElement>("p2-round-1");
            _p2Round2 = root.Q<VisualElement>("p2-round-2");
            _timerLabel = root.Q<Label>("timer-label");
            _p2CpuLabel = root.Q<Label>("p2-cpu-label");

            bool announcementBound = _announcement.Bind(root);
            _comboDisplay.Bind(root);
            _trainingHud.Bind(root);
            _meterHud.Bind(root);

            _bound = _p1HealthFill != null && _timerLabel != null && announcementBound;
            return _bound;
        }

        private void ApplyBarsAndHeader(MatchState state, MatchRules rules)
        {
            if (!_bound) return;

            float p1Ratio = GetHealthRatio(state.P1.Health);
            float p2Ratio = GetHealthRatio(state.P2.Health);
            _p1HealthFill.style.width = Length.Percent(p1Ratio * 100f);
            _p1DamageFill.style.width = Length.Percent(_p1TrailRatio * 100f);
            _p2HealthFill.style.width = Length.Percent(p2Ratio * 100f);
            _p2DamageFill.style.width = Length.Percent(_p2TrailRatio * 100f);

            float flashT = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 16f);
            Color lowColor = Color.Lerp(LowHealthDarkRed, LowHealthBrightRed, flashT);
            bool p1Low = state.P1.Health > 0 && state.P1.Health * 4 < CombatConfig.MaxHealth;
            bool p2Low = state.P2.Health > 0 && state.P2.Health * 4 < CombatConfig.MaxHealth;
            _p1HealthFill.style.backgroundColor = p1Low ? lowColor : HealthyBarColor;
            _p2HealthFill.style.backgroundColor = p2Low ? lowColor : HealthyBarColor;

            _p1Round1.EnableInClassList("round-dot--won", state.P1RoundWins >= 1);
            _p1Round2.EnableInClassList("round-dot--won", state.P1RoundWins >= 2);
            _p2Round1.EnableInClassList("round-dot--won", state.P2RoundWins >= 1);
            _p2Round2.EnableInClassList("round-dot--won", state.P2RoundWins >= 2);

            if (rules == null || rules.RoundTimeTicks <= 0)
            {
                _timerLabel.text = "\u221E";
                _timerLabel.RemoveFromClassList("timer-low");
            }
            else
            {
                int seconds = (state.TimerTicks + TickClock.TicksPerSecond - 1) / TickClock.TicksPerSecond;
                _timerLabel.text = seconds.ToString("00");
                _timerLabel.EnableInClassList("timer-low", seconds < 10);
            }
        }

        private void ApplyCpuLabel(string labelText)
        {
            if (_p2CpuLabel == null) return;
            bool hasLabel = !string.IsNullOrEmpty(labelText);
            _p2CpuLabel.text = hasLabel ? labelText : string.Empty;
            _p2CpuLabel.style.display = hasLabel ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static void UpdateDamageTrail(float targetRatio, ref float lastRatio, ref float trailRatio, ref float holdTimer, float deltaTime)
        {
            if (targetRatio > trailRatio)
            {
                trailRatio = targetRatio;
                holdTimer = 0f;
            }
            else if (targetRatio < lastRatio - 0.0001f)
            {
                holdTimer = DamageTrailHoldSeconds;
            }
            else if (trailRatio > targetRatio)
            {
                if (holdTimer > 0f)
                {
                    holdTimer = Mathf.Max(0f, holdTimer - deltaTime);
                }
                else
                {
                    trailRatio = Mathf.MoveTowards(trailRatio, targetRatio, DamageTrailShrinkSpeed * deltaTime);
                }
            }

            lastRatio = targetRatio;
        }

        private static float GetHealthRatio(int health) => Mathf.Clamp01(health / (float)CombatConfig.MaxHealth);
    }
}
