using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class MatchRunner : MonoBehaviour
    {
        private const float CameraMinX = -2.5f;
        private const float CameraMaxX = 2.5f;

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
            _match = new Match();
            _clock = new TickClock();
            _inputReader = new PlayerInputReader();

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            SyncVisuals();
            SnapCamera();
        }

        private void Update()
        {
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
                    fontSize = 16,
                    alignment = TextAnchor.UpperLeft,
                    padding = new RectOffset(10, 10, 8, 8)
                };
                _debugLabelStyle.normal.textColor = Color.white;
            }

            MatchState state = _match.State;
            string p1Facing = state.P1.FacingRight ? "Right" : "Left";
            string p2Facing = state.P2.FacingRight ? "Right" : "Left";

            string text =
                $"Tick: {state.Tick}\n" +
                $"P1: X={state.P1.X} Facing={p1Facing} | Input: {_lastP1Input.Buttons}\n" +
                $"P2: X={state.P2.X} Facing={p2Facing} | Input: {_lastP2Input.Buttons}";

            GUI.Label(new Rect(16f, 16f, 520f, 78f), text, _debugLabelStyle);
        }

        private void SyncVisuals()
        {
            if (_match == null)
            {
                return;
            }

            MatchState state = _match.State;
            SetVisualX(fighter1Visual, state.P1.X / (float)MatchState.UnitsPerMeter);
            SetVisualX(fighter2Visual, state.P2.X / (float)MatchState.UnitsPerMeter);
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

        private static void SetVisualX(Transform target, float xMeters)
        {
            if (target == null)
            {
                return;
            }

            Vector3 pos = target.position;
            pos.x = xMeters;
            target.position = pos;
        }
    }
}
