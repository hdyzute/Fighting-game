using System.Collections.Generic;
using GamePK.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GamePK.Runtime
{
    public sealed class MatchRunner : MonoBehaviour
    {
        private const float UnitsToMeters = 1f / MatchState.UnitsPerMeter;

        [Header("Data Assets")]
        [SerializeField] private MoveAsset lightMove;
        [SerializeField] private MoveAsset mediumMove;
        [SerializeField] private MoveAsset heavyMove;
        [SerializeField] private MoveAsset crouchLightMove;
        [SerializeField] private MoveAsset crouchMediumMove;
        [SerializeField] private MoveAsset crouchHeavyMove;
        [SerializeField] private MoveAsset airLightMove;
        [SerializeField] private MoveAsset airMediumMove;
        [SerializeField] private MoveAsset airHeavyMove;
        [SerializeField] private FeelSettings feelSettings;

        [Header("Components")]
        [SerializeField] private FighterView fighterView;
        [SerializeField] private DebugHud debugHud;
        [SerializeField] private MatchHud matchHud;
        [SerializeField] private HitEffects hitEffects;
        [SerializeField] private CameraShake cameraShake;
        [SerializeField] private CombatAudio combatAudio;

        private Match _match;
        private TickClock _clock;
        private PlayerInputReader _inputReader;
        private TrainingSession _training;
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

        private void Awake()
        {
            _clock = new TickClock();
            _inputReader = new PlayerInputReader();
            _training = new TrainingSession();
            _activeFeel = feelSettings != null ? feelSettings : (_fallbackFeel = ScriptableObject.CreateInstance<FeelSettings>());

            if (fighterView == null) fighterView = GetComponent<FighterView>() ?? gameObject.AddComponent<FighterView>();
            if (debugHud == null) debugHud = GetComponent<DebugHud>() ?? gameObject.AddComponent<DebugHud>();
            if (matchHud == null) matchHud = FindAnyObjectByType<MatchHud>();
            if (hitEffects == null) hitEffects = GetComponent<HitEffects>() ?? gameObject.AddComponent<HitEffects>();
            if (cameraShake == null) cameraShake = GetComponent<CameraShake>() ?? gameObject.AddComponent<CameraShake>();
            if (combatAudio == null) combatAudio = GetComponent<CombatAudio>() ?? gameObject.AddComponent<CombatAudio>();

            fighterView.EnsureInitialized();
            ResetMatch();
        }

        private void OnDestroy() { if (_fallbackFeel != null) Destroy(_fallbackFeel); }

        private void Update()
        {
            if (HandleHotkeys()) return;

            float rawDt = Time.unscaledDeltaTime;
            float simDt = ComputeSimulatedDelta(rawDt);

            _lastP1Input = _inputReader.ReadPlayer1();
            FrameInput humanP2Input = _inputReader.ReadPlayer2();
            if (!_training.Dummy.IsControllingP2(_match.Rules)) _lastP2Input = humanP2Input;

            int ticks = _clock.Advance(simDt);
            for (int i = 0; i < ticks; i++)
            {
                bool wasRoundEnd = _match.State.Phase == MatchPhase.RoundEnd;
                _lastP2Input = _training.ResolveP2Input(_match.State, _match.Rules, humanP2Input);
                _match.Tick(_lastP1Input, _lastP2Input);
                _training.ObserveTick(_match.State, _match.Rules, _match.Events, _lastP1Input);
                if (wasRoundEnd && _match.State.Phase == MatchPhase.Fighting)
                {
                    ResetRoundVisuals(_match.State);
                    _training.OnTrainingAutoReset();
                    matchHud?.ResetHud(_match.State, _match.Rules, _training);
                }
                DispatchEvents(_match.Events, _match.State);
            }

            hitEffects.TickVisuals(simDt);
            fighterView.UpdateView(_match.State, _lastP1Input, _lastP2Input, _activeFeel, _showDebugBoxes, cameraShake, rawDt);
            matchHud?.UpdateHud(_match.State, _match.Rules, rawDt, _training);
            debugHud.UpdateData(_match.State, _match.Rules, _lastP1Input, _lastP2Input, _showDebugBoxes, cameraShake.ShakeEnabled, _debugSlowMo);
        }

        private bool HandleHotkeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;

            if (kb.f1Key.wasPressedThisFrame) _showDebugBoxes = !_showDebugBoxes;
            if (kb.f2Key.wasPressedThisFrame) cameraShake.ToggleEnabled();
            if (kb.f3Key.wasPressedThisFrame) _debugSlowMo = !_debugSlowMo;
            if (kb.f4Key.wasPressedThisFrame) debugHud.ToggleVisible();
            if (kb.f5Key.wasPressedThisFrame) { ResetMatch(); return true; }
            if (kb.f6Key.wasPressedThisFrame) { _trainingMode = !_trainingMode; if (_trainingMode) _training.OnEnterTrainingMode(); ResetMatch(); return true; }
            if (_trainingMode && kb.f7Key.wasPressedThisFrame) _training.CycleDummyMode();
            if (_trainingMode && kb.f8Key.wasPressedThisFrame) _training.ToggleDummyTech();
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

            bool koThisTick = HasKoEvent(events);
            for (int i = 0; i < events.Count; i++)
            {
                CombatEvent ev = events[i];
                combatAudio.HandleEvent(ev, state, _match.Rules, koThisTick);
                matchHud?.HandleEvent(ev, state, _match.Rules);
                debugHud.HandleEvent(ev);
                HandleVisualEvent(ev, state, koThisTick);
            }
        }

        private void HandleVisualEvent(CombatEvent ev, MatchState state, bool koThisTick)
        {
            switch (ev.Type)
            {
                case CombatEventType.Hit:
                    if (!koThisTick)
                    {
                        StrengthFeelProfile profile = _activeFeel.GetProfile(ev.Strength, false);
                        float hitstopSec = state.HitstopTicks / (float)TickClock.TicksPerSecond;
                        hitEffects.SpawnHit(ToWorld(ev.X, ev.Y), GetAttackDir(ev.Player, state), ev.Strength, false, _activeFeel);
                        cameraShake.Trigger(profile.CameraShakeAmplitude, hitstopSec);
                        fighterView.ApplySquash(ev.Target, profile.SquashPercent);
                    }
                    break;

                case CombatEventType.Blocked:
                {
                    StrengthFeelProfile profile = _activeFeel.GetProfile(ev.Strength, false);
                    float hitstopSec = state.HitstopTicks / (float)TickClock.TicksPerSecond;
                    float shakeRatio = _activeFeel.BlockShakeRatio > 0f ? _activeFeel.BlockShakeRatio : 0.5f;
                    hitEffects.SpawnBlock(ToWorld(ev.X, ev.Y), GetAttackDir(ev.Player, state), ev.Strength, _activeFeel);
                    cameraShake.Trigger(profile.CameraShakeAmplitude * shakeRatio, hitstopSec);
                    break;
                }

                case CombatEventType.KO:
                {
                    StrengthFeelProfile koProfile = _activeFeel.GetProfile(ev.Strength, true);
                    float koHitstopSec = CombatConfig.KoHitstop / (float)TickClock.TicksPerSecond;
                    hitEffects.SpawnHit(ToWorld(ev.X, ev.Y), GetAttackDir(ev.Player, state), ev.Strength, true, _activeFeel);
                    cameraShake.Trigger(koProfile.CameraShakeAmplitude, koHitstopSec);
                    if (ev.Target == 1 || ev.Target == 0) fighterView.ApplySquash(1, koProfile.SquashPercent);
                    if (ev.Target == 2 || ev.Target == 0) fighterView.ApplySquash(2, koProfile.SquashPercent);
                    _koSlowMoPending = true;
                    _koSlowMoRemaining = 0f;
                    break;
                }

                case CombatEventType.JumpStarted:
                    hitEffects.SpawnDust(ToWorld(ev.X, ev.Y), false); break;
                case CombatEventType.Landed:
                    hitEffects.SpawnDust(ToWorld(ev.X, ev.Y), (ev.Player == 1 ? state.P1 : state.P2).Action == FighterAction.KnockedDown); break;
                case CombatEventType.RoundStart:
                    if (state.Tick > 0) ResetRoundVisuals(state); break;
                case CombatEventType.ThrowLand:
                    cameraShake.Trigger(_activeFeel.GetProfile(AttackStrength.Heavy, false).CameraShakeAmplitude, 0.22f);
                    hitEffects.SpawnDust(ToWorld(ev.X, 0), true); break;
                case CombatEventType.ThrowTech:
                    hitEffects.SpawnThrowTech(ToWorld(ev.X, ev.Y), _activeFeel); break;
            }
        }

        private void ResetMatch()
        {
            MoveSet moveSet = new MoveSet(
                ToData(lightMove), ToData(mediumMove), ToData(heavyMove),
                ToData(crouchLightMove), ToData(crouchMediumMove), ToData(crouchHeavyMove),
                ToData(airLightMove), ToData(airMediumMove), ToData(airHeavyMove));

            _match = new Match(moveSet, moveSet, _trainingMode ? MatchRules.Training : MatchRules.Versus);
            _clock.Reset();
            _lastP1Input = default;
            _lastP2Input = default;

            ResetRoundVisuals(_match.State);
            _training.OnResetMatch();
            debugHud.ResetThrowLog();
            matchHud?.ResetHud(_match.State, _match.Rules, _training);
            DispatchEvents(_match.Events, _match.State);
            debugHud.UpdateData(_match.State, _match.Rules, _lastP1Input, _lastP2Input, _showDebugBoxes, cameraShake.ShakeEnabled, _debugSlowMo);
        }

        private void ResetRoundVisuals(MatchState state)
        {
            _koSlowMoPending = false;
            _koSlowMoRemaining = 0f;
            hitEffects.ResetAll();
            cameraShake.ResetShake();
            fighterView.ResetView(state, _activeFeel, _showDebugBoxes);
        }

        private static MoveData ToData(MoveAsset asset) => asset != null ? asset.ToMoveData() : null;

        private static bool HasKoEvent(IReadOnlyList<CombatEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
                if (events[i].Type == CombatEventType.KO) return true;
            return false;
        }

        private static Vector3 ToWorld(int x, int y) => new Vector3(x * UnitsToMeters, y * UnitsToMeters, 0f);

        private static int GetAttackDir(int player, MatchState state) =>
            player == 1 ? (state.P1.FacingRight ? 1 : -1) : player == 2 ? (state.P2.FacingRight ? 1 : -1) : 1;
    }
}
