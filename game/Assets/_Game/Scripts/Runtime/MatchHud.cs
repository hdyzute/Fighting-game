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
        private float _appliedP1Hp = -1f;
        private float _appliedP2Hp = -1f;
        private float _appliedP1Trail = -1f;
        private float _appliedP2Trail = -1f;
        private int _appliedP1Wins = -1;
        private int _appliedP2Wins = -1;
        private int _appliedTimerSec = int.MinValue;
        private string _appliedCpuLabel;
        private bool _appliedShowTraining;
        private bool _appliedTrainingInit;
        private int _appliedLowPulseStep = -1;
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
            if (!_appliedTrainingInit || showTraining != _appliedShowTraining)
            {
                _appliedTrainingInit = true;
                _appliedShowTraining = showTraining;
                _hudRoot?.EnableInClassList("hud-root--training", showTraining);
                if (!showTraining)
                {
                    _trainingHud.Update(MatchRules.Versus, null);
                }
            }

            if (showTraining)
            {
                _trainingHud.Update(rules, training);
            }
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
            _appliedP1Hp = -1f;
            _appliedP2Hp = -1f;
            _appliedP1Trail = -1f;
            _appliedP2Trail = -1f;
            _appliedP1Wins = -1;
            _appliedP2Wins = -1;
            _appliedTimerSec = int.MinValue;
            _appliedCpuLabel = null;
            _appliedTrainingInit = false;
            _appliedLowPulseStep = -1;
            return _bound;
        }

        private void ApplyBarsAndHeader(MatchState state, MatchRules rules)
        {
            if (!_bound) return;

            float p1Ratio = GetHealthRatio(state.P1.Health);
            float p2Ratio = GetHealthRatio(state.P2.Health);
            if (!Mathf.Approximately(p1Ratio, _appliedP1Hp))
            {
                _appliedP1Hp = p1Ratio;
                _p1HealthFill.style.width = Length.Percent(p1Ratio * 100f);
            }

            if (!Mathf.Approximately(_p1TrailRatio, _appliedP1Trail))
            {
                _appliedP1Trail = _p1TrailRatio;
                _p1DamageFill.style.width = Length.Percent(_p1TrailRatio * 100f);
            }

            if (!Mathf.Approximately(p2Ratio, _appliedP2Hp))
            {
                _appliedP2Hp = p2Ratio;
                _p2HealthFill.style.width = Length.Percent(p2Ratio * 100f);
            }

            if (!Mathf.Approximately(_p2TrailRatio, _appliedP2Trail))
            {
                _appliedP2Trail = _p2TrailRatio;
                _p2DamageFill.style.width = Length.Percent(_p2TrailRatio * 100f);
            }

            bool p1Low = state.P1.Health > 0 && state.P1.Health * 4 < CombatConfig.MaxHealth;
            bool p2Low = state.P2.Health > 0 && state.P2.Health * 4 < CombatConfig.MaxHealth;
            int pulseStep = (p1Low || p2Low) ? Mathf.FloorToInt(Time.unscaledTime * 20f) : -1;
            if (pulseStep != _appliedLowPulseStep)
            {
                _appliedLowPulseStep = pulseStep;
                float flashT = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 16f);
                Color lowColor = Color.Lerp(LowHealthDarkRed, LowHealthBrightRed, flashT);
                _p1HealthFill.style.backgroundColor = p1Low ? lowColor : HealthyBarColor;
                _p2HealthFill.style.backgroundColor = p2Low ? lowColor : HealthyBarColor;
            }

            if (state.P1RoundWins != _appliedP1Wins)
            {
                _appliedP1Wins = state.P1RoundWins;
                _p1Round1.EnableInClassList("round-dot--won", state.P1RoundWins >= 1);
                _p1Round2.EnableInClassList("round-dot--won", state.P1RoundWins >= 2);
            }

            if (state.P2RoundWins != _appliedP2Wins)
            {
                _appliedP2Wins = state.P2RoundWins;
                _p2Round1.EnableInClassList("round-dot--won", state.P2RoundWins >= 1);
                _p2Round2.EnableInClassList("round-dot--won", state.P2RoundWins >= 2);
            }

            int timerSec = (rules == null || rules.RoundTimeTicks <= 0)
                ? -1
                : (state.TimerTicks + TickClock.TicksPerSecond - 1) / TickClock.TicksPerSecond;
            if (timerSec != _appliedTimerSec)
            {
                _appliedTimerSec = timerSec;
                if (timerSec < 0)
                {
                    _timerLabel.text = "\u221E";
                    _timerLabel.RemoveFromClassList("timer-low");
                }
                else
                {
                    _timerLabel.text = timerSec.ToString("00");
                    _timerLabel.EnableInClassList("timer-low", timerSec < 10);
                }
            }
        }

        private void ApplyCpuLabel(string labelText)
        {
            if (_p2CpuLabel == null) return;
            string normalized = labelText ?? string.Empty;
            if (normalized == _appliedCpuLabel) return;
            _appliedCpuLabel = normalized;
            bool hasLabel = normalized.Length > 0;
            _p2CpuLabel.text = normalized;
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
