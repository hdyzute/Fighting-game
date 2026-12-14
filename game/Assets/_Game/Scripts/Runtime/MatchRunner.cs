using System.Collections.Generic;
using GamePK.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GamePK.Runtime
{
    public sealed partial class MatchRunner : MonoBehaviour
    {
        private Match _match;
        private MoveSet _cachedMoveSet;
        private TickClock _clock;
        private PlayerInputReader _inputReader;
        private TrainingSession _training;
        private MatchOpponentManager _opponent;
        private AutoCaptureScript _autoCapture;
        private FeelSettings _activeFeel;
        private FeelSettings _fallbackFeel;

        private FrameInput _lastP1Input;
        private FrameInput _lastP2Input;
        private bool _showDebugBoxes;
        private bool _debugSlowMo;
        private bool _trainingMode;
        private bool _koSlowMoPending;
        private float _koSlowMoRemaining;

        public Match Match => _match;

        private void OnDestroy() => Destroy(_fallbackFeel);
        public void RestartFromOverlay() => ResetMatch();
        public void ResetForAutoCapture() => ResetMatch();

        public void SetCaptureCameraOverride(Vector3? position, Vector3? lookAt) =>
            fighterView?.SetCaptureCameraOverride(position, lookAt);

        public Vector3 GetP1RightHandPositionForAutoCapture() =>
            fighterView != null ? fighterView.GetP1RightHandPosition() : Vector3.up * 1.25f;

        public void SetDebugBoxesForAutoCapture(bool enabled)
        {
            _showDebugBoxes = enabled;
            matchHud?.SetHideTrainingForCapture(_autoCapture != null && !enabled);
            if (_match != null) matchHud?.UpdateHud(_match.State, _match.Rules, 0f, _training, _opponent.GetHudLabel(_match.Rules));
        }

        private void Update()
        {
            float rawDt = Time.unscaledDeltaTime;
            if (_autoCapture == null && menuOverlay != null && menuOverlay.TickOverlay(rawDt)) return;
            if (_autoCapture == null && HandleHotkeys()) return;

            if (_autoCapture != null && _autoCapture.IsCapturingFrame)
            {
                fighterView.UpdateView(_match.State, _lastP1Input, _lastP2Input, _activeFeel, _showDebugBoxes, cameraShake, 0f);
                return;
            }

            AutoCaptureSession.RecordGameplayFrame(rawDt, _autoCapture != null ? _autoCapture.CurrentStepName : null);
            float simDt = ComputeSimulatedDelta(rawDt);
            FrameInput humanP1Input = _inputReader.ReadPlayer1();
            FrameInput humanP2Input = _inputReader.ReadPlayer2();
            bool automatedP2 = _training.Dummy.IsControllingP2(_match.Rules) || _opponent.IsCpuActive(_match.Rules);
            if (!automatedP2) _lastP2Input = humanP2Input;

            int ticks = _autoCapture != null ? 1 : _clock.Advance(simDt);
            for (int i = 0; i < ticks; i++)
            {
                bool wasRoundEnd = _match.State.Phase == MatchPhase.RoundEnd;
                _lastP1Input = _autoCapture != null ? _autoCapture.NextP1Input(_match.State) : humanP1Input;
                _lastP2Input = _autoCapture != null
                    ? _autoCapture.NextP2Input(_match.State)
                    : (_match.Rules.IsTraining
                        ? _training.ResolveP2Input(_match.State, _match.Rules, humanP2Input)
                        : _opponent.ResolveP2Input(_match.State, _match.Rules, humanP2Input));
                _match.Tick(_lastP1Input, _lastP2Input);
                _training.ObserveTick(_match.State, _match.Rules, _match.Events, _lastP1Input);
                if (wasRoundEnd && _match.State.Phase == MatchPhase.Fighting)
                {
                    ResetRoundVisuals(_match.State);
                    _training.OnTrainingAutoReset();
                    matchHud?.ResetHud(_match.State, _match.Rules, _training, _opponent.GetHudLabel(_match.Rules));
                }

                DispatchEvents(_match.Events, _match.State);
                if (_autoCapture != null && _autoCapture.AfterTick(_match.State)) break;
                if (_match.State.Phase == MatchPhase.MatchEnd)
                {
                    menuOverlay?.OnMatchEnded(_match.State);
                    break;
                }
            }

            hitEffects.TickVisuals(simDt);
            fighterView.UpdateView(_match.State, _lastP1Input, _lastP2Input, _activeFeel, _showDebugBoxes, cameraShake, rawDt);
            matchHud?.UpdateHud(_match.State, _match.Rules, rawDt, _training, _opponent.GetHudLabel(_match.Rules));
            debugHud.UpdateData(_match.State, _match.Rules, _lastP1Input, _lastP2Input, _showDebugBoxes, cameraShake.ShakeEnabled, _debugSlowMo, _opponent.GetDebugStatus(_match.Rules));
        }

        private bool HandleHotkeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;
            if (kb.f1Key.wasPressedThisFrame) _showDebugBoxes = !_showDebugBoxes;
            if (kb.f2Key.wasPressedThisFrame) cameraShake.ToggleEnabled();
            if (kb.f3Key.wasPressedThisFrame) _debugSlowMo = !_debugSlowMo;
            if (kb.f4Key.wasPressedThisFrame) debugHud.ToggleVisible();
            if (kb.f10Key.wasPressedThisFrame) fighterView.ToggleModelMode();
            if (kb.f5Key.wasPressedThisFrame)
            {
                ResetMatch();
                return true;
            }
            if (kb.f6Key.wasPressedThisFrame)
            {
                _trainingMode = !_trainingMode;
                if (_trainingMode) _training.OnEnterTrainingMode();
                GameSession.SyncMatchMode(_trainingMode, _opponent.Mode);
                ResetMatch();
                return true;
            }
            if (_trainingMode && kb.f7Key.wasPressedThisFrame) _training.CycleDummyMode();
            if (_trainingMode && kb.f8Key.wasPressedThisFrame) _training.ToggleDummyTech();
            if (!_trainingMode && kb.f9Key.wasPressedThisFrame)
            {
                _opponent.CycleMode();
                GameSession.SyncMatchMode(_trainingMode, _opponent.Mode);
                ResetMatch();
                return true;
            }
            return false;
        }

        private float ComputeSimulatedDelta(float rawDt)
        {
            if (_koSlowMoPending && _match.State.HitstopTicks == 0)
            {
                _koSlowMoPending = false;
                _koSlowMoRemaining = _activeFeel.KoSlowMoDuration;
            }
            float timeScale = 1f;
            if (_koSlowMoRemaining > 0f)
            {
                _koSlowMoRemaining = Mathf.Max(0f, _koSlowMoRemaining - rawDt);
                timeScale *= _activeFeel.KoSlowMoScale;
            }
            if (_debugSlowMo) timeScale *= _activeFeel.DebugSlowMoScale;
            return rawDt * timeScale;
        }

        private void DispatchEvents(IReadOnlyList<CombatEvent> events, MatchState state)
        {
            if (events == null || events.Count == 0) return;

            bool koThisTick = CombatVisualEvents.HasKoEvent(events);
            for (int i = 0; i < events.Count; i++)
            {
                CombatEvent ev = events[i];
                combatAudio.HandleEvent(ev, state, _match.Rules, koThisTick);
                matchHud?.HandleEvent(ev, state, _match.Rules);
                debugHud.HandleEvent(ev);
                CombatVisualEvents.Handle(
                    ev, state, koThisTick, _activeFeel, hitEffects, cameraShake, fighterView,
                    ref _koSlowMoPending, ref _koSlowMoRemaining, ResetRoundVisuals);
            }
        }

        private void ResetMatch()
        {
            EnsureMoveSetLoaded();
            _match = new Match(_cachedMoveSet, _cachedMoveSet, _trainingMode ? MatchRules.Training : MatchRules.Versus);
            _clock.Reset();
            _lastP1Input = default;
            _lastP2Input = default;
            ResetRoundVisuals(_match.State);
            _training.OnResetMatch();
            _opponent.OnResetMatch();
            debugHud.ResetThrowLog();
            matchHud?.ResetHud(_match.State, _match.Rules, _training, _opponent.GetHudLabel(_match.Rules));
            DispatchEvents(_match.Events, _match.State);
            debugHud.UpdateData(_match.State, _match.Rules, _lastP1Input, _lastP2Input, _showDebugBoxes, cameraShake.ShakeEnabled, _debugSlowMo, _opponent.GetDebugStatus(_match.Rules));
        }

        private void ResetRoundVisuals(MatchState state)
        {
            _koSlowMoPending = false;
            _koSlowMoRemaining = 0f;
            hitEffects.ResetAll();
            cameraShake.ResetShake();
            fighterView.ResetView(state, _activeFeel, _showDebugBoxes);
        }
    }
}
