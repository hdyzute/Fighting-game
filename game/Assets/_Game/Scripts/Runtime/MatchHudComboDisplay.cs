using GamePK.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace GamePK.Runtime
{
    internal sealed class MatchHudComboDisplay
    {
        private const float ComboPopUpDuration = 0.09f;
        private const float ComboSettleDuration = 0.14f;
        private const float ComboEndHoldSeconds = 1.0f;
        private const float ComboFadeSeconds = 0.35f;
        private const float TechDisplaySeconds = 1.0f;

        private struct ComboSlot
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

        private ComboSlot _p1Combo;
        private ComboSlot _p2Combo;
        private Label _p1TechLabel;
        private Label _p2TechLabel;
        private float _p1TechRemaining;
        private float _p2TechRemaining;

        public void Bind(VisualElement root)
        {
            _p1Combo.Box = root.Q<VisualElement>("p1-combo-box");
            _p1Combo.HitsLabel = root.Q<Label>("p1-combo-hits");
            _p1Combo.DamageLabel = root.Q<Label>("p1-combo-damage");

            _p2Combo.Box = root.Q<VisualElement>("p2-combo-box");
            _p2Combo.HitsLabel = root.Q<Label>("p2-combo-hits");
            _p2Combo.DamageLabel = root.Q<Label>("p2-combo-damage");

            _p1TechLabel = root.Q<Label>("p1-tech-label");
            _p2TechLabel = root.Q<Label>("p2-tech-label");

            if (!_p1Combo.Visible) HideCombo(ref _p1Combo);
            if (!_p2Combo.Visible) HideCombo(ref _p2Combo);
            if (_p1TechRemaining <= 0f && _p1TechLabel != null) _p1TechLabel.style.display = DisplayStyle.None;
            if (_p2TechRemaining <= 0f && _p2TechLabel != null) _p2TechLabel.style.display = DisplayStyle.None;
        }

        public void ResetAll()
        {
            HideCombo(ref _p1Combo);
            HideCombo(ref _p2Combo);
            HideTechLabels();
        }

        public void ResetCombosOnly()
        {
            HideCombo(ref _p1Combo);
            HideCombo(ref _p2Combo);
        }

        public void ShowTech(int player)
        {
            if (player == 1 || player == 0) ShowTechLabel(_p1TechLabel, ref _p1TechRemaining);
            if (player == 2 || player == 0) ShowTechLabel(_p2TechLabel, ref _p2TechRemaining);
        }

        public void Update(MatchState state, float deltaTime)
        {
            UpdateCombo(ref _p1Combo, state.P2, deltaTime);
            UpdateCombo(ref _p2Combo, state.P1, deltaTime);
            UpdateTechLabel(_p1TechLabel, ref _p1TechRemaining, deltaTime);
            UpdateTechLabel(_p2TechLabel, ref _p2TechRemaining, deltaTime);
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

        private static void HideCombo(ref ComboSlot display)
        {
            display.Visible = false;
            display.Ended = false;
            display.LastHits = 0;
            display.LastDamage = 0;
            display.PopElapsed = 0f;
            display.EndElapsed = 0f;
            if (display.Box != null) display.Box.style.display = DisplayStyle.None;
        }

        private static void UpdateCombo(ref ComboSlot display, FighterState victim, float deltaTime)
        {
            if (display.Box == null || display.HitsLabel == null || display.DamageLabel == null) return;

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

            if (!display.Visible) return;

            display.PopElapsed += deltaTime;
            float scale;
            if (display.PopElapsed < ComboPopUpDuration)
            {
                scale = Mathf.Lerp(0.70f, 1.30f, display.PopElapsed / ComboPopUpDuration);
            }
            else if (display.PopElapsed < ComboPopUpDuration + ComboSettleDuration)
            {
                scale = Mathf.Lerp(1.30f, 1.0f, (display.PopElapsed - ComboPopUpDuration) / ComboSettleDuration);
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

                display.Box.style.opacity = display.EndElapsed > ComboEndHoldSeconds
                    ? 1f - Mathf.Clamp01((display.EndElapsed - ComboEndHoldSeconds) / ComboFadeSeconds)
                    : 1f;
            }
        }
    }
}
