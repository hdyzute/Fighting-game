using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed partial class MatchRunner
    {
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
        [SerializeField] private MoveAsset projectileMove;
        [SerializeField] private MoveAsset rushMove;
        [SerializeField] private MoveAsset antiAirMove;
        [SerializeField] private MoveAsset superMove;
        [SerializeField] private FeelSettings feelSettings;
        [SerializeField] private CpuProfileAsset cpuEasyProfile;
        [SerializeField] private CpuProfileAsset cpuNormalProfile;
        [SerializeField] private CpuProfileAsset cpuHardProfile;

        [Header("Components")]
        [SerializeField] private FighterView fighterView;
        [SerializeField] private DebugHud debugHud;
        [SerializeField] private MatchHud matchHud;
        [SerializeField] private ArenaMenuOverlay menuOverlay;
        [SerializeField] private HitEffects hitEffects;
        [SerializeField] private CameraShake cameraShake;
        [SerializeField] private CombatAudio combatAudio;

        private void Awake()
        {
            _clock = new TickClock();
            _inputReader = new PlayerInputReader();
            _training = new TrainingSession();
            _opponent = new MatchOpponentManager(ToProfile(cpuEasyProfile), ToProfile(cpuNormalProfile), ToProfile(cpuHardProfile));
            _activeFeel = feelSettings != null ? feelSettings : (_fallbackFeel = ScriptableObject.CreateInstance<FeelSettings>());

            if (fighterView == null) fighterView = GetComponent<FighterView>() ?? gameObject.AddComponent<FighterView>();
            if (debugHud == null) debugHud = GetComponent<DebugHud>() ?? gameObject.AddComponent<DebugHud>();
            if (matchHud == null) matchHud = FindAnyObjectByType<MatchHud>();
            if (menuOverlay == null) menuOverlay = FindAnyObjectByType<ArenaMenuOverlay>();
            if (hitEffects == null) hitEffects = GetComponent<HitEffects>() ?? gameObject.AddComponent<HitEffects>();
            if (cameraShake == null) cameraShake = GetComponent<CameraShake>() ?? gameObject.AddComponent<CameraShake>();
            if (combatAudio == null) combatAudio = GetComponent<CombatAudio>() ?? gameObject.AddComponent<CombatAudio>();

            GameSession.InitializeArenaMatch(out _trainingMode, _opponent, _training, combatAudio, cameraShake);
            _autoCapture = AutoCaptureSession.AttachIfEnabled(this);
            matchHud?.SetHideTrainingForCapture(_autoCapture != null);
            fighterView.EnsureInitialized();
            PixelModeController.AttachIfEnabled(Camera.main);
            menuOverlay?.Bind(this);
            ResetMatch();
            WarmupAllEffects();
        }

        private void EnsureMoveSetLoaded()
        {
            if (_cachedMoveSet != null)
            {
                return;
            }

            _cachedMoveSet = new MoveSet(
                ToData(lightMove), ToData(mediumMove), ToData(heavyMove),
                ToData(crouchLightMove), ToData(crouchMediumMove), ToData(crouchHeavyMove),
                ToData(airLightMove), ToData(airMediumMove), ToData(airHeavyMove),
                ToData(projectileMove), ToData(rushMove), ToData(antiAirMove), ToData(superMove));
        }

        private void WarmupAllEffects()
        {
            hitEffects.Warmup();
            fighterView.WarmupEffects();
        }

        private static MoveData ToData(MoveAsset asset) => asset != null ? asset.ToMoveData() : null;
        private static CpuProfile ToProfile(CpuProfileAsset asset) => asset != null ? asset.ToProfileData() : null;
    }
}
