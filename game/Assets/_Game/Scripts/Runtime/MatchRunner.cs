using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class MatchRunner : MonoBehaviour
    {
        [SerializeField] private Transform fighter1Visual;
        [SerializeField] private Transform fighter2Visual;

        private Match _match;
        private TickClock _clock;
        private GUIStyle _debugLabelStyle;

        public Match Match => _match;

        private void Awake()
        {
            _match = new Match();
            _clock = new TickClock();
            SyncVisuals();
        }

        private void Update()
        {
            int ticks = _clock.Advance(Time.unscaledDeltaTime);
            for (int i = 0; i < ticks; i++)
            {
                _match.Tick(default, default);
            }

            SyncVisuals();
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
                    fontSize = 18,
                    alignment = TextAnchor.MiddleLeft
                };
                _debugLabelStyle.normal.textColor = Color.white;
            }

            GUI.Label(new Rect(16f, 16f, 200f, 34f), $"Tick: {_match.State.Tick}", _debugLabelStyle);
        }

        private void SyncVisuals()
        {
            if (_match == null)
            {
                return;
            }

            MatchState state = _match.State;
            SetVisualX(fighter1Visual, state.Player1X / (float)MatchState.UnitsPerMeter);
            SetVisualX(fighter2Visual, state.Player2X / (float)MatchState.UnitsPerMeter);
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
