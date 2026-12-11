using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class DebugHud : MonoBehaviour
    {
        private MatchState _state;
        private MatchRules _rules;
        private FrameInput _p1Input;
        private FrameInput _p2Input;
        private bool _showDebugBoxes;
        private bool _shakeEnabled;
        private bool _debugSlowMo;
        private bool _visible;
        private string _lastThrowStatus = "None";
        private string _cpuStatus = "HUMAN";
        private FighterAction _prevP1Action;
        private FighterAction _prevP2Action;

        private GUIStyle _debugLabelStyle;

        public bool IsVisible => _visible;

        public void ToggleVisible()
        {
            _visible = !_visible;
        }

        public void ResetThrowLog()
        {
            _lastThrowStatus = "None";
            _prevP1Action = FighterAction.Standing;
            _prevP2Action = FighterAction.Standing;
        }

        public void HandleEvent(CombatEvent ev)
        {
            if (ev.Type == CombatEventType.ThrowLand)
            {
                _lastThrowStatus = $"P{ev.Player} Throw Hit (tick {ev.Tick})";
            }
            else if (ev.Type == CombatEventType.ThrowTech)
            {
                _lastThrowStatus = ev.Player == 0
                    ? $"Mutual Tech (tick {ev.Tick})"
                    : $"P{ev.Player} Tech (tick {ev.Tick})";
            }
        }

        public void UpdateData(
            MatchState state,
            MatchRules rules,
            FrameInput p1Input,
            FrameInput p2Input,
            bool showDebugBoxes,
            bool shakeEnabled,
            bool debugSlowMo,
            string cpuStatus = "HUMAN")
        {
            _state = state;
            _rules = rules;
            _p1Input = p1Input;
            _p2Input = p2Input;
            _showDebugBoxes = showDebugBoxes;
            _shakeEnabled = shakeEnabled;
            _debugSlowMo = debugSlowMo;
            _cpuStatus = string.IsNullOrEmpty(cpuStatus) ? "HUMAN" : cpuStatus;

            if (state != null)
            {
                if (_prevP1Action == FighterAction.ThrowAttempt && state.P1.Action == FighterAction.Standing)
                    _lastThrowStatus = $"P1 Throw Whiff (tick {state.Tick})";
                if (_prevP2Action == FighterAction.ThrowAttempt && state.P2.Action == FighterAction.Standing)
                    _lastThrowStatus = $"P2 Throw Whiff (tick {state.Tick})";
                _prevP1Action = state.P1.Action;
                _prevP2Action = state.P2.Action;
            }
        }

        private void OnGUI()
        {
            if (!_visible || _state == null)
            {
                return;
            }

            EnsureGuiStyles();
            DrawDebugInfo(_state);
        }

        private void EnsureGuiStyles()
        {
            if (_debugLabelStyle == null)
            {
                _debugLabelStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 14,
                    alignment = TextAnchor.UpperLeft,
                    padding = new RectOffset(10, 10, 6, 6)
                };
                _debugLabelStyle.normal.textColor = Color.white;
            }
        }

        private void DrawDebugInfo(MatchState state)
        {
            FighterState p1 = state.P1;
            FighterState p2 = state.P2;
            string p1Facing = p1.FacingRight ? "Right" : "Left";
            string p2Facing = p2.FacingRight ? "Right" : "Left";
            string p1Guard = FormatGuard(HitResolver.GetGuardStance(p1, _p1Input, p2.X));
            string p2Guard = FormatGuard(HitResolver.GetGuardStance(p2, _p2Input, p1.X));
            string boxesState = _showDebugBoxes ? "ON" : "OFF";
            string shakeState = _shakeEnabled ? "ON" : "OFF";
            string slowState = _debugSlowMo ? "0.25x" : "1.0x";
            string modeName = _rules != null && _rules.RoundTimeTicks <= 0 ? "Training" : "Versus";

            string text =
                $"Tick: {state.Tick} | Mode: {modeName} | P2: {_cpuStatus} | Phase: {state.Phase}({state.PhaseTick}) | R{state.RoundNumber} ({state.P1RoundWins}-{state.P2RoundWins}) | Timer: {state.TimerTicks} | Hitstop: {state.HitstopTicks}\n" +
                $"F1 Boxes: {boxesState} | F2 Shake: {shakeState} | F3 Slow: {slowState} | F4 Debug | F5 Reset | F6 Mode | F7 Dummy | F8 Tech | F9 CPU\n" +
                $"P1: HP={p1.Health} M={p1.Meter} X={p1.X} Y={p1.Y} Facing={p1Facing} Action={p1.Action}({p1.ActionTick}){p1Guard} | ComboTaken={p1.ComboCount}({p1.ComboDamage}) | Input: {_p1Input.Buttons}\n" +
                $"P2: HP={p2.Health} M={p2.Meter} X={p2.X} Y={p2.Y} Facing={p2Facing} Action={p2.Action}({p2.ActionTick}){p2Guard} | ComboTaken={p2.ComboCount}({p2.ComboDamage}) | Input: {_p2Input.Buttons}\n" +
                $"Last Throw: {_lastThrowStatus}";

            GUI.Label(new Rect(20f, 110f, 1080f, 106f), text, _debugLabelStyle);
        }

        private static string FormatGuard(BlockStance stance)
        {
            if (stance == BlockStance.Standing) return " [đỡ đứng]";
            if (stance == BlockStance.Crouching) return " [đỡ ngồi]";
            return string.Empty;
        }
    }
}
