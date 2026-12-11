using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class DebugHud : MonoBehaviour
    {
        private MatchState _state;
        private FrameInput _p1Input;
        private FrameInput _p2Input;
        private bool _showDebugBoxes;
        private bool _shakeEnabled;
        private bool _debugSlowMo;

        private Texture2D _whiteTexture;
        private GUIStyle _debugLabelStyle;
        private GUIStyle _healthTextStyle;
        private GUIStyle _koTitleStyle;
        private GUIStyle _koSubtitleStyle;

        private void Awake()
        {
            _whiteTexture = new Texture2D(1, 1);
            _whiteTexture.SetPixel(0, 0, Color.white);
            _whiteTexture.Apply();
        }

        private void OnDestroy()
        {
            if (_whiteTexture != null)
            {
                Destroy(_whiteTexture);
            }
        }

        public void UpdateData(
            MatchState state,
            FrameInput p1Input,
            FrameInput p2Input,
            bool showDebugBoxes,
            bool shakeEnabled,
            bool debugSlowMo)
        {
            _state = state;
            _p1Input = p1Input;
            _p2Input = p2Input;
            _showDebugBoxes = showDebugBoxes;
            _shakeEnabled = shakeEnabled;
            _debugSlowMo = debugSlowMo;
        }

        private void OnGUI()
        {
            if (_state == null)
            {
                return;
            }

            EnsureGuiStyles();
            DrawHealthBars(_state);
            DrawDebugInfo(_state);

            if (_state.IsOver)
            {
                DrawKoBanner(_state);
            }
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

            if (_healthTextStyle == null)
            {
                _healthTextStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _healthTextStyle.normal.textColor = Color.white;
            }

            if (_koTitleStyle == null)
            {
                _koTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 72,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _koTitleStyle.normal.textColor = new Color(1f, 0.85f, 0.15f);
            }

            if (_koSubtitleStyle == null)
            {
                _koSubtitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 26,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _koSubtitleStyle.normal.textColor = Color.white;
            }
        }

        private void DrawHealthBars(MatchState state)
        {
            float margin = 20f;
            float centerGap = 60f;
            float barWidth = Mathf.Max(160f, (Screen.width - margin * 2f - centerGap) * 0.5f);
            float barHeight = 28f;
            float top = 14f;

            float p1Ratio = Mathf.Clamp01(state.P1.Health / (float)CombatConfig.MaxHealth);
            Rect p1Bg = new Rect(margin, top, barWidth, barHeight);
            DrawRect(p1Bg, new Color(0.12f, 0.12f, 0.14f, 0.9f));
            Rect p1Fill = new Rect(margin + barWidth * (1f - p1Ratio), top + 2f, barWidth * p1Ratio, barHeight - 4f);
            DrawRect(p1Fill, new Color(0.18f, 0.55f, 0.98f, 1f));
            GUI.Label(p1Bg, $"P1: {state.P1.Health} / {CombatConfig.MaxHealth}", _healthTextStyle);

            float p2Left = margin + barWidth + centerGap;
            float p2Ratio = Mathf.Clamp01(state.P2.Health / (float)CombatConfig.MaxHealth);
            Rect p2Bg = new Rect(p2Left, top, barWidth, barHeight);
            DrawRect(p2Bg, new Color(0.12f, 0.12f, 0.14f, 0.9f));
            Rect p2Fill = new Rect(p2Left, top + 2f, barWidth * p2Ratio, barHeight - 4f);
            DrawRect(p2Fill, new Color(0.92f, 0.24f, 0.24f, 1f));
            GUI.Label(p2Bg, $"P2: {state.P2.Health} / {CombatConfig.MaxHealth}", _healthTextStyle);
        }

        private void DrawDebugInfo(MatchState state)
        {
            FighterState p1 = state.P1;
            FighterState p2 = state.P2;
            string p1Facing = p1.FacingRight ? "Right" : "Left";
            string p2Facing = p2.FacingRight ? "Right" : "Left";
            string p1Guard = FormatGuard(HitResolver.GetGuardStance(p1, _p1Input));
            string p2Guard = FormatGuard(HitResolver.GetGuardStance(p2, _p2Input));
            string boxesState = _showDebugBoxes ? "ON" : "OFF";
            string shakeState = _shakeEnabled ? "ON" : "OFF";
            string slowState = _debugSlowMo ? "0.25x" : "1.0x";

            string text =
                $"Tick: {state.Tick} | Hitstop: {state.HitstopTicks} | F1 Boxes: {boxesState} | F2 Shake: {shakeState} | F3 Slow: {slowState} | F5 Reset\n" +
                $"P1: HP={p1.Health} X={p1.X} Y={p1.Y} Facing={p1Facing} Action={p1.Action}({p1.ActionTick}){p1Guard} | Input: {_p1Input.Buttons}\n" +
                $"P2: HP={p2.Health} X={p2.X} Y={p2.Y} Facing={p2Facing} Action={p2.Action}({p2.ActionTick}){p2Guard} | Input: {_p2Input.Buttons}";

            GUI.Label(new Rect(20f, 52f, 940f, 72f), text, _debugLabelStyle);
        }

        private static string FormatGuard(BlockStance stance)
        {
            if (stance == BlockStance.Standing) return " [đỡ đứng]";
            if (stance == BlockStance.Crouching) return " [đỡ ngồi]";
            return string.Empty;
        }

        private void DrawKoBanner(MatchState state)
        {
            float boxW = 460f;
            float boxH = 170f;
            Rect bg = new Rect((Screen.width - boxW) * 0.5f, (Screen.height - boxH) * 0.45f, boxW, boxH);
            DrawRect(bg, new Color(0f, 0f, 0f, 0.72f));

            GUI.Label(new Rect(bg.x, bg.y + 8f, bg.width, 84f), "K.O.", _koTitleStyle);

            string winnerText = state.Winner == MatchWinner.Player1
                ? "Người 1 thắng — F5 để chơi lại"
                : state.Winner == MatchWinner.Player2
                    ? "Người 2 thắng — F5 để chơi lại"
                    : "Hòa — F5 để chơi lại";

            GUI.Label(new Rect(bg.x, bg.y + 98f, bg.width, 52f), winnerText, _koSubtitleStyle);
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _whiteTexture);
            GUI.color = prev;
        }
    }
}
