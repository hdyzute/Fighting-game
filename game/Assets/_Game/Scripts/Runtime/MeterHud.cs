using GamePK.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace GamePK.Runtime
{
    internal sealed class MeterHud
    {
        private static readonly Color P1FillColor = new Color(0.18f, 0.72f, 1.0f, 1f);
        private static readonly Color P2FillColor = new Color(1.0f, 0.42f, 0.20f, 1f);
        private static readonly Color SuperGoldA = new Color(1.0f, 0.84f, 0.22f, 1f);
        private static readonly Color SuperGoldB = new Color(1.0f, 0.98f, 0.78f, 1f);

        private VisualElement _p1Fill;
        private VisualElement _p2Fill;
        private Label _p1SuperLabel;
        private Label _p2SuperLabel;
        private int _lastP1Meter = -1;
        private int _lastP2Meter = -1;
        private int _lastPulseStep = -1;
        private bool _bound;

        public void Bind(VisualElement root)
        {
            if (root == null)
            {
                _bound = false;
                return;
            }

            _p1Fill = root.Q<VisualElement>("p1-meter-fill");
            _p2Fill = root.Q<VisualElement>("p2-meter-fill");
            _p1SuperLabel = root.Q<Label>("p1-super-label");
            _p2SuperLabel = root.Q<Label>("p2-super-label");
            _lastP1Meter = -1;
            _lastP2Meter = -1;
            _lastPulseStep = -1;
            _bound = _p1Fill != null && _p2Fill != null;
        }

        public void Update(MatchState state)
        {
            if (!_bound || state == null)
            {
                return;
            }

            int p1Meter = state.P1.Meter;
            int p2Meter = state.P2.Meter;
            bool anyFull = p1Meter >= CombatConfig.MaxMeter || p2Meter >= CombatConfig.MaxMeter;
            int pulseStep = anyFull ? Mathf.FloorToInt(Time.unscaledTime * 20f) : -1;

            if (p1Meter == _lastP1Meter && p2Meter == _lastP2Meter && pulseStep == _lastPulseStep)
            {
                return;
            }

            float flashT = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f);
            Color superColor = Color.Lerp(SuperGoldA, SuperGoldB, flashT);

            if (p1Meter != _lastP1Meter || (p1Meter >= CombatConfig.MaxMeter && pulseStep != _lastPulseStep))
            {
                ApplyMeter(_p1Fill, _p1SuperLabel, p1Meter, P1FillColor, superColor, flashT);
                _lastP1Meter = p1Meter;
            }

            if (p2Meter != _lastP2Meter || (p2Meter >= CombatConfig.MaxMeter && pulseStep != _lastPulseStep))
            {
                ApplyMeter(_p2Fill, _p2SuperLabel, p2Meter, P2FillColor, superColor, flashT);
                _lastP2Meter = p2Meter;
            }

            _lastPulseStep = pulseStep;
        }

        private static void ApplyMeter(
            VisualElement fill,
            Label superLabel,
            int meter,
            Color baseColor,
            Color superColor,
            float flashT)
        {
            float ratio = Mathf.Clamp01(meter / (float)CombatConfig.MaxMeter);
            bool full = meter >= CombatConfig.MaxMeter;

            fill.style.width = Length.Percent(ratio * 100f);
            fill.style.backgroundColor = full ? superColor : baseColor;

            if (superLabel != null)
            {
                superLabel.style.display = full ? DisplayStyle.Flex : DisplayStyle.None;
                if (full)
                {
                    superLabel.style.opacity = Mathf.Lerp(0.65f, 1.0f, flashT);
                }
            }
        }
    }
}
