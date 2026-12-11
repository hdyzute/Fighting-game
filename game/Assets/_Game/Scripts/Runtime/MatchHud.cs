using GamePK.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace GamePK.Runtime
{
    public sealed class MatchHud : MonoBehaviour
    {
        private const float DamageTrailHoldSeconds = 0.5f;
        private const float DamageTrailShrinkSpeed = 0.55f;
        private const float PopUpDuration = 0.12f;
        private const float SettleDuration = 0.16f;
        private const float FadeOutDuration = 0.22f;
        private const float ComboPopUpDuration = 0.09f;
        private const float ComboSettleDuration = 0.14f;
        private const float ComboEndHoldSeconds = 1.0f;
        private const float ComboFadeSeconds = 0.35f;
        private const float TechDisplaySeconds = 1.0f;

        private struct ComboDisplay
        {
            public VisualElement Box;
            public Label HitsLabel;
            public Label DamageLabel;
            public int LastHits;
            public int LastDamage;
            public bool Visible;
            public bool Ended;
            public float PopElapsed;
            public float EndElapsed;
        }

        private static readonly Color HealthyBarColor = new Color(0.18f, 0.83f, 0.42f, 1f);
        private static readonly Color LowHealthDarkRed = new Color(0.76f, 0.06f, 0.06f, 1f);
        private static readonly Color LowHealthBrightRed = new Color(1.0f, 0.36f, 0.28f, 1f);

        private enum AnnouncementKind
        {
            Round,
            Fight,
            KO,
            Win
        }

        [SerializeField] private UIDocument uiDocument;

        private readonly TrainingHud _trainingHud = new TrainingHud();
        private readonly MeterHud _meterHud = new MeterHud();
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
        private VisualElement _announcementBox;
        private Label _announcementTitle;
        private Label _announcementSubtitle;

        private float _p1LastRatio = 1f;
        private float _p2LastRatio = 1f;
        private float _p1TrailRatio = 1f;
        private float _p2TrailRatio = 1f;
        private float _p1TrailHold;
        private float _p2TrailHold;

        private bool _announcementVisible;
        private float _announcementElapsed;
        private float _announcementHoldDuration;
        private ComboDisplay _p1Combo;
        private ComboDisplay _p2Combo;
        private Label _p1TechLabel;
        private Label _p2TechLabel;
        private Label _p2CpuLabel;
        private float _p1TechRemaining;
        private float _p2TechRemaining;
        private bool _bound;

        private void OnEnable()
        {
            TryBindVisualTree();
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

            HideAnnouncement();
            HideCombo(ref _p1Combo);
            HideCombo(ref _p2Combo);
            HideTechLabels();
            ApplyBarsAndHeader(state, rules);
            ApplyCpuLabel(p2OpponentLabel);
            _meterHud.Update(state);
            _hudRoot?.EnableInClassList("hud-root--training", rules != null && rules.IsTraining);
            _trainingHud.Update(rules, training);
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
                    HideCombo(ref _p1Combo);
                    HideCombo(ref _p2Combo);

                    bool isFinal = rules != null &&
                                   rules.RoundsToWin > 1 &&
                                   state.P1RoundWins >= rules.RoundsToWin - 1 &&
                                   state.P2RoundWins >= rules.RoundsToWin - 1;
                    string title = isFinal ? "FINAL ROUND" : $"ROUND {ev.RoundNumber}";
                    ShowAnnouncement(title, null, AnnouncementKind.Round, 0f);
                    break;
                }

                case CombatEventType.Fight:
                    ShowAnnouncement("FIGHT!", null, AnnouncementKind.Fight, 0.75f);
                    break;

                case CombatEventType.KO:
                {
                    string koText = ev.Player == 0 ? "DOUBLE K.O." : "K.O.";
                    ShowAnnouncement(koText, null, AnnouncementKind.KO, 0f);
                    break;
                }

                case CombatEventType.TimeOver:
                    ShowAnnouncement("TIME", null, AnnouncementKind.KO, 0f);
                    break;

                case CombatEventType.MatchWon:
                {
                    string winText = ev.Player == 1
                        ? "PLAYER 1 WINS"
                        : ev.Player == 2
                            ? "PLAYER 2 WINS"
                            : "DRAW";
                    ShowAnnouncement(winText, "Press J or 1 to rematch", AnnouncementKind.Win, 0f);
                    break;
                }

                case CombatEventType.ThrowTech:
                    if (ev.Player == 1 || ev.Player == 0) ShowTechLabel(_p1TechLabel, ref _p1TechRemaining);
                    if (ev.Player == 2 || ev.Player == 0) ShowTechLabel(_p2TechLabel, ref _p2TechRemaining);
                    break;
            }
        }

        public void UpdateHud(MatchState state, MatchRules rules, float rawDeltaTime, TrainingSession training = null, string p2OpponentLabel = null)
        {
            if (state == null || !TryBindVisualTree())
            {
                return;
            }

            if (rules != null && rules.IsTraining && state.Phase == MatchPhase.Fighting && _announcementVisible)
            {
                HideAnnouncement();
            }

            float p1Ratio = GetHealthRatio(state.P1.Health);
            float p2Ratio = GetHealthRatio(state.P2.Health);

            UpdateDamageTrail(p1Ratio, ref _p1LastRatio, ref _p1TrailRatio, ref _p1TrailHold, rawDeltaTime);
            UpdateDamageTrail(p2Ratio, ref _p2LastRatio, ref _p2TrailRatio, ref _p2TrailHold, rawDeltaTime);

            ApplyBarsAndHeader(state, rules);
            ApplyCpuLabel(p2OpponentLabel);
            UpdateComboCounter(ref _p1Combo, state.P2, rawDeltaTime);
            UpdateComboCounter(ref _p2Combo, state.P1, rawDeltaTime);
            UpdateTechLabel(_p1TechLabel, ref _p1TechRemaining, rawDeltaTime);
            UpdateTechLabel(_p2TechLabel, ref _p2TechRemaining, rawDeltaTime);
            UpdateAnnouncementAnimation(rawDeltaTime);
            _meterHud.Update(state);
            _hudRoot?.EnableInClassList("hud-root--training", rules != null && rules.IsTraining);
            _trainingHud.Update(rules, training);
        }

        private bool TryBindVisualTree()
        {
            if (_bound && _p1HealthFill != null)
            {
                return true;
            }

            if (uiDocument == null)
            {
                uiDocument = GetComponent<UIDocument>();
            }

            if (uiDocument == null || uiDocument.rootVisualElement == null)
            {
                return false;
            }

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
            _announcementBox = root.Q<VisualElement>("announcement-box");
            _announcementTitle = root.Q<Label>("announcement-title");
            _announcementSubtitle = root.Q<Label>("announcement-subtitle");

            _p1Combo.Box = root.Q<VisualElement>("p1-combo-box");
            _p1Combo.HitsLabel = root.Q<Label>("p1-combo-hits");
            _p1Combo.DamageLabel = root.Q<Label>("p1-combo-damage");

            _p2Combo.Box = root.Q<VisualElement>("p2-combo-box");
            _p2Combo.HitsLabel = root.Q<Label>("p2-combo-hits");
            _p2Combo.DamageLabel = root.Q<Label>("p2-combo-damage");
            _p1TechLabel = root.Q<Label>("p1-tech-label");
            _p2TechLabel = root.Q<Label>("p2-tech-label");
            _p2CpuLabel = root.Q<Label>("p2-cpu-label");
            _trainingHud.Bind(root);
            _meterHud.Bind(root);

            _bound = _p1HealthFill != null && _timerLabel != null && _announcementBox != null;
            if (_bound && !_announcementVisible)
            {
                HideAnnouncement();
            }

            if (_bound)
            {
                if (!_p1Combo.Visible) HideCombo(ref _p1Combo);
                if (!_p2Combo.Visible) HideCombo(ref _p2Combo);
                if (_p1TechRemaining <= 0f && _p1TechLabel != null) _p1TechLabel.style.display = DisplayStyle.None;
                if (_p2TechRemaining <= 0f && _p2TechLabel != null) _p2TechLabel.style.display = DisplayStyle.None;
            }

            return _bound;
        }

        private void ApplyBarsAndHeader(MatchState state, MatchRules rules)
        {
            if (!_bound)
            {
                return;
            }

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

        private void ShowAnnouncement(string title, string subtitle, AnnouncementKind kind, float holdDuration)
        {
            if (!_bound)
            {
                return;
            }

            _announcementVisible = true;
            _announcementElapsed = 0f;
            _announcementHoldDuration = holdDuration;

            _announcementTitle.text = title;
            _announcementTitle.EnableInClassList("announcement-title--fight", kind == AnnouncementKind.Fight);
            _announcementTitle.EnableInClassList("announcement-title--ko", kind == AnnouncementKind.KO);
            _announcementTitle.EnableInClassList("announcement-title--win", kind == AnnouncementKind.Win);

            bool hasSubtitle = !string.IsNullOrEmpty(subtitle);
            _announcementSubtitle.text = hasSubtitle ? subtitle : string.Empty;
            _announcementSubtitle.style.display = hasSubtitle ? DisplayStyle.Flex : DisplayStyle.None;

            _announcementBox.style.display = DisplayStyle.Flex;
            _announcementBox.style.opacity = 1f;
            _announcementBox.style.scale = new Scale(new Vector2(0.55f, 0.55f));
        }

        private void HideAnnouncement()
        {
            _announcementVisible = false;
            _announcementElapsed = 0f;
            _announcementHoldDuration = 0f;
            if (_announcementBox != null)
            {
                _announcementBox.style.display = DisplayStyle.None;
            }
        }

        private void UpdateAnnouncementAnimation(float deltaTime)
        {
            if (!_announcementVisible || _announcementBox == null)
            {
                return;
            }

            _announcementElapsed += deltaTime;

            float scale;
            float alpha = 1f;
            float introEnd = PopUpDuration + SettleDuration;

            if (_announcementElapsed < PopUpDuration)
            {
                float t = _announcementElapsed / PopUpDuration;
                float eased = 1f - (1f - t) * (1f - t);
                scale = Mathf.Lerp(0.55f, 1.28f, eased);
            }
            else if (_announcementElapsed < introEnd)
            {
                float t = (_announcementElapsed - PopUpDuration) / SettleDuration;
                scale = Mathf.Lerp(1.28f, 1.0f, t);
            }
            else if (_announcementHoldDuration > 0f && _announcementElapsed >= introEnd + _announcementHoldDuration)
            {
                float fadeElapsed = _announcementElapsed - (introEnd + _announcementHoldDuration);
                if (fadeElapsed >= FadeOutDuration)
                {
                    HideAnnouncement();
                    return;
                }

                float t = fadeElapsed / FadeOutDuration;
                scale = Mathf.Lerp(1.0f, 0.85f, t);
                alpha = 1f - t;
            }
            else
            {
                scale = 1.0f;
            }

            _announcementBox.style.scale = new Scale(new Vector2(scale, scale));
            _announcementBox.style.opacity = alpha;
        }

        private static void UpdateDamageTrail(
            float targetRatio,
            ref float lastRatio,
            ref float trailRatio,
            ref float holdTimer,
            float deltaTime)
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

        private static void HideCombo(ref ComboDisplay display)
        {
            display.Visible = false;
            display.Ended = false;
            display.LastHits = 0;
            display.LastDamage = 0;
            display.PopElapsed = 0f;
            display.EndElapsed = 0f;
            if (display.Box != null)
            {
                display.Box.style.display = DisplayStyle.None;
            }
        }

        private static void UpdateComboCounter(ref ComboDisplay display, FighterState victim, float deltaTime)
        {
            if (display.Box == null || display.HitsLabel == null || display.DamageLabel == null)
            {
                return;
            }

            bool victimInComboState = victim.Action == FighterAction.Hitstun ||
                                      victim.Action == FighterAction.AirHitstun ||
                                      victim.Action == FighterAction.KnockedDown ||
                                      victim.Action == FighterAction.KoLaunched;

            if (victimInComboState && victim.ComboCount >= 2)
            {
                bool updated = !display.Visible ||
                               display.Ended ||
                               victim.ComboCount != display.LastHits ||
                               victim.ComboDamage != display.LastDamage;
                if (updated)
                {
                    display.Visible = true;
                    display.Ended = false;
                    display.LastHits = victim.ComboCount;
                    display.LastDamage = victim.ComboDamage;
                    display.PopElapsed = 0f;
                    display.EndElapsed = 0f;
                    display.HitsLabel.text = $"{victim.ComboCount} HITS";
                    display.DamageLabel.text = $"{victim.ComboDamage} DMG";
                    display.Box.style.display = DisplayStyle.Flex;
                    display.Box.style.opacity = 1f;
                }
            }
            else if (display.Visible && !display.Ended)
            {
                display.Ended = true;
                display.EndElapsed = 0f;
            }

            if (!display.Visible)
            {
                return;
            }

            display.PopElapsed += deltaTime;
            float scale;
            if (display.PopElapsed < ComboPopUpDuration)
            {
                float t = display.PopElapsed / ComboPopUpDuration;
                scale = Mathf.Lerp(0.70f, 1.30f, t);
            }
            else if (display.PopElapsed < ComboPopUpDuration + ComboSettleDuration)
            {
                float t = (display.PopElapsed - ComboPopUpDuration) / ComboSettleDuration;
                scale = Mathf.Lerp(1.30f, 1.0f, t);
            }
            else
            {
                scale = 1.0f;
            }

            display.Box.style.scale = new Scale(new Vector2(scale, scale));

            if (display.Ended)
            {
                display.EndElapsed += deltaTime;
                if (display.EndElapsed >= ComboEndHoldSeconds + ComboFadeSeconds)
                {
                    HideCombo(ref display);
                    return;
                }

                if (display.EndElapsed > ComboEndHoldSeconds)
                {
                    float fadeT = (display.EndElapsed - ComboEndHoldSeconds) / ComboFadeSeconds;
                    display.Box.style.opacity = 1f - Mathf.Clamp01(fadeT);
                }
                else
                {
                    display.Box.style.opacity = 1f;
                }
            }
        }

        private void HideTechLabels()
        {
            _p1TechRemaining = 0f;
            _p2TechRemaining = 0f;
            if (_p1TechLabel != null) _p1TechLabel.style.display = DisplayStyle.None;
            if (_p2TechLabel != null) _p2TechLabel.style.display = DisplayStyle.None;
        }

        private static void ShowTechLabel(Label label, ref float remaining)
        {
            if (label == null) return;
            remaining = TechDisplaySeconds;
            label.style.display = DisplayStyle.Flex;
            label.style.opacity = 1f;
        }

        private static void UpdateTechLabel(Label label, ref float remaining, float deltaTime)
        {
            if (label == null || remaining <= 0f) return;
            remaining -= deltaTime;
            if (remaining <= 0f)
            {
                remaining = 0f;
                label.style.display = DisplayStyle.None;
                return;
            }

            label.style.opacity = remaining < 0.25f ? Mathf.Clamp01(remaining / 0.25f) : 1f;
        }

        private void ApplyCpuLabel(string labelText)
        {
            if (_p2CpuLabel == null)
            {
                return;
            }

            bool hasLabel = !string.IsNullOrEmpty(labelText);
            _p2CpuLabel.text = hasLabel ? labelText : string.Empty;
            _p2CpuLabel.style.display = hasLabel ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static float GetHealthRatio(int health)
        {
            return Mathf.Clamp01(health / (float)CombatConfig.MaxHealth);
        }
    }
}
