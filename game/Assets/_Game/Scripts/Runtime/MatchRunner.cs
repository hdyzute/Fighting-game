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

        private Match _match;
        private TickClock _clock;
        private PlayerInputReader _inputReader;
        private FrameInput _lastP1Input;
        private FrameInput _lastP2Input;
        private GUIStyle _debugLabelStyle;

        public Match Match => _match;

        private void Awake()
        {
            _clock = new TickClock();
            _inputReader = new PlayerInputReader();

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            ResetMatch();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.f5Key.wasPressedThisFrame)
            {
                ResetMatch();
                return;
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

            if (_debugLabelStyle == null)
            {
                _debugLabelStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 15,
                    alignment = TextAnchor.UpperLeft,
                    padding = new RectOffset(10, 10, 8, 8)
                };
                _debugLabelStyle.normal.textColor = Color.white;
            }

            MatchState state = _match.State;
            FighterState p1 = state.P1;
            FighterState p2 = state.P2;
            string p1Facing = p1.FacingRight ? "Right" : "Left";
            string p2Facing = p2.FacingRight ? "Right" : "Left";

            string text =
                $"Tick: {state.Tick}  (F5: Reset)\n" +
                $"P1: X={p1.X} Y={p1.Y} Facing={p1Facing} Action={p1.Action}({p1.ActionTick}) | Input: {_lastP1Input.Buttons}\n" +
                $"P2: X={p2.X} Y={p2.Y} Facing={p2Facing} Action={p2.Action}({p2.ActionTick}) | Input: {_lastP2Input.Buttons}";

            GUI.Label(new Rect(16f, 16f, 700f, 78f), text, _debugLabelStyle);
        }

        private void ResetMatch()
        {
            _match = new Match();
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
            ApplyFighterVisual(fighter1Visual, state.P1);
            ApplyFighterVisual(fighter2Visual, state.P2);
        }

        private static void ApplyFighterVisual(Transform target, FighterState fighter)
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

            // Capsule gốc cao 2 m nên khoảng cách từ tâm đến chân đúng bằng scaleY.
            Vector3 pos = target.position;
            pos.x = fighter.X / (float)MatchState.UnitsPerMeter;
            pos.y = fighter.Y / (float)MatchState.UnitsPerMeter + scaleY;
            target.position = pos;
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
    }
}
