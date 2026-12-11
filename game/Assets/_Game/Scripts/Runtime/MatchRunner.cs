using GamePK.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GamePK.Runtime
{
    public sealed class MatchRunner : MonoBehaviour
    {
        private const float CameraMinX = -2.5f;
        private const float CameraMaxX = 2.5f;
        private const float StandingCapsuleScaleY = 0.9f;  // Chiều cao 1,8 m (capsule gốc 2 m)
        private const float CrouchingCapsuleScaleY = 0.55f; // Chiều cao 1,1 m

        [SerializeField] private Transform fighter1Visual;
        [SerializeField] private Transform fighter2Visual;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float cameraFollowSpeed = 10f;

        [Header("Move Assets (shared by both fighters)")]
        [SerializeField] private MoveAsset lightMove;
        [SerializeField] private MoveAsset mediumMove;
        [SerializeField] private MoveAsset heavyMove;

        private Match _match;
        private TickClock _clock;
        private PlayerInputReader _inputReader;
        private MoveSet _sharedMoveSet;
        private FrameInput _lastP1Input;
        private FrameInput _lastP2Input;
        private bool _showDebugBoxes;

        private CombatVisualOverlay _overlay;
        private MeshRenderer _fighter1Renderer;
        private MeshRenderer _fighter2Renderer;
        private Material _fighter1BaseMat;
        private Material _fighter2BaseMat;

        private Texture2D _whiteTexture;
        private GUIStyle _debugLabelStyle;
        private GUIStyle _healthTextStyle;
        private GUIStyle _koTitleStyle;
        private GUIStyle _koSubtitleStyle;

        public Match Match => _match;

        private void Awake()
        {
            _clock = new TickClock();
            _inputReader = new PlayerInputReader();
            _sharedMoveSet = BuildMoveSet();
            _overlay = new CombatVisualOverlay();

            CacheFighterRenderers();

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            _whiteTexture = new Texture2D(1, 1);
            _whiteTexture.SetPixel(0, 0, Color.white);
            _whiteTexture.Apply();

            ResetMatch();
        }

        private void OnDestroy()
        {
            _overlay?.Dispose();
            if (_whiteTexture != null)
            {
                Destroy(_whiteTexture);
            }
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame)
                {
                    _showDebugBoxes = !_showDebugBoxes;
                }

                if (kb.f5Key.wasPressedThisFrame)
                {
                    ResetMatch();
                    return;
                }
            }

            float dt = Time.unscaledDeltaTime;
            _lastP1Input = _inputReader.ReadPlayer1();
            _lastP2Input = _inputReader.ReadPlayer2();

            int ticks = _clock.Advance(dt);
            for (int i = 0; i < ticks; i++)
            {
                _match.Tick(_lastP1Input, _lastP2Input);
            }

            SyncVisuals();
            UpdateCamera(dt);
        }

        private void OnGUI()
        {
            if (_match == null)
            {
                return;
            }

            EnsureGuiStyles();
            MatchState state = _match.State;

            DrawHealthBars(state);
            DrawDebugInfo(state);

            if (state.IsOver)
            {
                DrawKoBanner(state);
            }
        }

        private MoveSet BuildMoveSet()
        {
            return new MoveSet(
                lightMove != null ? lightMove.ToMoveData() : null,
                mediumMove != null ? mediumMove.ToMoveData() : null,
                heavyMove != null ? heavyMove.ToMoveData() : null);
        }

        private void CacheFighterRenderers()
        {
            if (fighter1Visual != null)
            {
                _fighter1Renderer = fighter1Visual.GetComponent<MeshRenderer>();
                if (_fighter1Renderer != null)
                {
                    _fighter1BaseMat = _fighter1Renderer.sharedMaterial;
                }
            }

            if (fighter2Visual != null)
            {
                _fighter2Renderer = fighter2Visual.GetComponent<MeshRenderer>();
                if (_fighter2Renderer != null)
                {
                    _fighter2BaseMat = _fighter2Renderer.sharedMaterial;
                }
            }
        }

        private void ResetMatch()
        {
            _sharedMoveSet = BuildMoveSet();
            _match = new Match(_sharedMoveSet, _sharedMoveSet);
            _clock.Reset();
            _lastP1Input = default;
            _lastP2Input = default;
            SyncVisuals();
            SnapCamera();
        }

        private void SyncVisuals()
        {
            if (_match == null)
            {
                return;
            }

            MatchState state = _match.State;
            bool inHitstop = state.HitstopTicks > 0;

            ApplyFighterVisual(fighter1Visual, _fighter1Renderer, _fighter1BaseMat, state.P1, inHitstop);
            ApplyFighterVisual(fighter2Visual, _fighter2Renderer, _fighter2BaseMat, state.P2, inHitstop);
            _overlay?.UpdateOverlay(state, _showDebugBoxes);
        }

        private void ApplyFighterVisual(
            Transform target,
            MeshRenderer renderer,
            Material baseMaterial,
            FighterState fighter,
            bool inHitstop)
        {
            if (target == null)
            {
                return;
            }

            bool isLow = fighter.Action == FighterAction.Crouching || fighter.Action == FighterAction.JumpSquat;
            float scaleY = isLow ? CrouchingCapsuleScaleY : StandingCapsuleScaleY;

            Vector3 scale = target.localScale;
            scale.y = scaleY;
            target.localScale = scale;

            Vector3 pos = target.position;
            pos.x = fighter.X / (float)MatchState.UnitsPerMeter;
            pos.y = fighter.Y / (float)MatchState.UnitsPerMeter + scaleY;
            target.position = pos;

            if (renderer != null && _overlay != null)
            {
                bool flashWhite = inHitstop && fighter.WasHitInCurrentHitstop;
                renderer.sharedMaterial = flashWhite ? _overlay.HitFlashMaterial : baseMaterial;
            }
        }

        private void SnapCamera()
        {
            if (cameraTransform == null || _match == null)
            {
                return;
            }

            Vector3 pos = cameraTransform.position;
            pos.x = ComputeTargetCameraX();
            cameraTransform.position = pos;
        }

        private void UpdateCamera(float deltaTime)
        {
            if (cameraTransform == null || _match == null)
            {
                return;
            }

            float targetX = ComputeTargetCameraX();
            Vector3 pos = cameraTransform.position;
            float t = 1f - Mathf.Exp(-cameraFollowSpeed * deltaTime);
            pos.x = Mathf.Lerp(pos.x, targetX, t);
            cameraTransform.position = pos;
        }

        private float ComputeTargetCameraX()
        {
            MatchState state = _match.State;
            float midpointMeters = ((state.P1.X + state.P2.X) * 0.5f) / MatchState.UnitsPerMeter;
            return Mathf.Clamp(midpointMeters, CameraMinX, CameraMaxX);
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

            // Người 1 (trái)
            float p1Ratio = Mathf.Clamp01(state.P1.Health / (float)CombatConfig.MaxHealth);
            Rect p1Bg = new Rect(margin, top, barWidth, barHeight);
            DrawRect(p1Bg, new Color(0.12f, 0.12f, 0.14f, 0.9f));
            Rect p1Fill = new Rect(margin + barWidth * (1f - p1Ratio), top + 2f, barWidth * p1Ratio, barHeight - 4f);
            DrawRect(p1Fill, new Color(0.18f, 0.55f, 0.98f, 1f));
            GUI.Label(p1Bg, $"P1: {state.P1.Health} / {CombatConfig.MaxHealth}", _healthTextStyle);

            // Người 2 (phải)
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
            string boxesState = _showDebugBoxes ? "ON" : "OFF";

            string text =
                $"Tick: {state.Tick} | Hitstop: {state.HitstopTicks} | F1 Boxes: {boxesState} | F5: Reset\n" +
                $"P1: HP={p1.Health} X={p1.X} Y={p1.Y} Facing={p1Facing} Action={p1.Action}({p1.ActionTick}) | Input: {_lastP1Input.Buttons}\n" +
                $"P2: HP={p2.Health} X={p2.X} Y={p2.Y} Facing={p2Facing} Action={p2.Action}({p2.ActionTick}) | Input: {_lastP2Input.Buttons}";

            GUI.Label(new Rect(20f, 52f, 760f, 72f), text, _debugLabelStyle);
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
