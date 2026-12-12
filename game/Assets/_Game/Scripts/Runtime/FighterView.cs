using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class FighterView : MonoBehaviour
    {
        private const float UnitsToMeters = 1f / MatchState.UnitsPerMeter;

        [SerializeField] private Transform fighter1Visual;
        [SerializeField] private Transform fighter2Visual;
        [SerializeField] private CharacterAnimatorDriver fighter1Model;
        [SerializeField] private CharacterAnimatorDriver fighter2Model;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float cameraFollowSpeed = 10f;
        [SerializeField] private Material swordTrailMaterial;
        [SerializeField] private Material p1SwordBladeMaterial;
        [SerializeField] private Material p2SwordBladeMaterial;
        [SerializeField] private Material blockShieldMaterial;

        private CombatVisualOverlay _overlay;
        private SpecialEffectsView _specialEffects;
        private SwordVisual _p1Sword;
        private SwordVisual _p2Sword;
        private GameObject _p1BlockShield;
        private GameObject _p2BlockShield;
        private Material _runtimeShieldMat;
        private MeshRenderer _fighter1Renderer;
        private MeshRenderer _fighter2Renderer;
        private Material _fighter1BaseMat;
        private Material _fighter2BaseMat;

        private float _p1Squash;
        private float _p2Squash;
        private AttackStrength _p1LastHitStrength = AttackStrength.Light;
        private AttackStrength _p2LastHitStrength = AttackStrength.Light;
        private int _p1ExpectedHitstun = 14;
        private int _p2ExpectedHitstun = 14;
        private bool _use3DModels = true;

        private Vector3 _cameraCurrentPosition;
        private Vector3 _cameraCurrentLookAt;
        private Camera _mainCamera;
        private bool _initialized;

        public bool Use3DModels => _use3DModels && HasBoth3DModels();

        public void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _overlay = new CombatVisualOverlay();
            _specialEffects = new SpecialEffectsView();

            _p1Sword = gameObject.AddComponent<SwordVisual>();
            _p1Sword.Initialize("P1", new Color(0.32f, 0.84f, 1.0f, 1f), swordTrailMaterial, p1SwordBladeMaterial);

            _p2Sword = gameObject.AddComponent<SwordVisual>();
            _p2Sword.Initialize("P2", new Color(1.0f, 0.42f, 0.22f, 1f), swordTrailMaterial, p2SwordBladeMaterial);

            Material shieldMat = ResolveShieldMaterial();
            _p1BlockShield = CreateShieldQuad("P1_BlockShield", shieldMat);
            _p2BlockShield = CreateShieldQuad("P2_BlockShield", shieldMat);

            if (fighter1Visual != null)
            {
                _fighter1Renderer = fighter1Visual.GetComponent<MeshRenderer>();
                if (_fighter1Renderer != null) _fighter1BaseMat = _fighter1Renderer.sharedMaterial;
            }

            if (fighter2Visual != null)
            {
                _fighter2Renderer = fighter2Visual.GetComponent<MeshRenderer>();
                if (_fighter2Renderer != null) _fighter2BaseMat = _fighter2Renderer.sharedMaterial;
            }

            fighter1Model?.EnsureInitialized();
            fighter2Model?.EnsureInitialized();
            ApplyVisualModeActiveState();

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (cameraTransform != null)
            {
                _mainCamera = cameraTransform.GetComponent<Camera>();
                _cameraCurrentPosition = cameraTransform.position;
                _cameraCurrentLookAt = new Vector3(0f, ArenaCameraMath.LookAtBaseY, 0f);
            }
        }

        private void OnDestroy()
        {
            _overlay?.Dispose();
            _specialEffects?.Dispose();
            if (_p1BlockShield != null) Destroy(_p1BlockShield);
            if (_p2BlockShield != null) Destroy(_p2BlockShield);
            if (_runtimeShieldMat != null) Destroy(_runtimeShieldMat);
        }

        public void ToggleModelMode()
        {
            if (!HasBoth3DModels())
            {
                return;
            }

            _use3DModels = !_use3DModels;
            ApplyVisualModeActiveState();
            _p1Sword?.ResetVisual();
            _p2Sword?.ResetVisual();
        }

        public void NotifyHitReceived(int targetPlayer, AttackStrength strength)
        {
            int expectedTicks = strength == AttackStrength.Heavy ? 25
                : strength == AttackStrength.Medium ? 18
                : 13;

            if (targetPlayer == 1)
            {
                _p1LastHitStrength = strength;
                _p1ExpectedHitstun = expectedTicks;
            }
            else if (targetPlayer == 2)
            {
                _p2LastHitStrength = strength;
                _p2ExpectedHitstun = expectedTicks;
            }
        }

        public void ApplySquash(int targetPlayer, float squashAmount)
        {
            if (targetPlayer == 1)
            {
                _p1Squash = Mathf.Max(_p1Squash, squashAmount);
            }
            else if (targetPlayer == 2)
            {
                _p2Squash = Mathf.Max(_p2Squash, squashAmount);
            }
        }

        public void ResetView(MatchState state, FeelSettings settings, bool showDebugBoxes)
        {
            EnsureInitialized();
            _p1Squash = 0f;
            _p2Squash = 0f;
            _p1LastHitStrength = AttackStrength.Light;
            _p2LastHitStrength = AttackStrength.Light;
            _p1ExpectedHitstun = 14;
            _p2ExpectedHitstun = 14;
            _p1Sword?.ResetVisual();
            _p2Sword?.ResetVisual();
            fighter1Model?.ResetDriver();
            fighter2Model?.ResetDriver();
            _specialEffects?.ResetAll();

            ApplyVisualModeActiveState();
            SyncVisuals(state, default, default, settings, showDebugBoxes, 0f);
            SnapCamera(state);
        }

        public void UpdateView(
            MatchState state,
            FrameInput p1Input,
            FrameInput p2Input,
            FeelSettings settings,
            bool showDebugBoxes,
            CameraShake cameraShake,
            float rawDeltaTime)
        {
            EnsureInitialized();
            UpdateSquashRecovery(state, settings, rawDeltaTime);
            SyncVisuals(state, p1Input, p2Input, settings, showDebugBoxes, rawDeltaTime);
            UpdateCamera(state, cameraShake, rawDeltaTime);
            _specialEffects?.UpdateEffects(state, cameraTransform, rawDeltaTime);
        }

        private bool HasBoth3DModels()
        {
            return fighter1Model != null &&
                   fighter2Model != null &&
                   fighter1Model.IsOperational &&
                   fighter2Model.IsOperational;
        }

        private void ApplyVisualModeActiveState()
        {
            bool modelsActive = Use3DModels;
            if (fighter1Visual != null) fighter1Visual.gameObject.SetActive(!modelsActive);
            if (fighter2Visual != null) fighter2Visual.gameObject.SetActive(!modelsActive);
            if (fighter1Model != null) fighter1Model.gameObject.SetActive(modelsActive);
            if (fighter2Model != null) fighter2Model.gameObject.SetActive(modelsActive);
        }

        private void UpdateSquashRecovery(MatchState state, FeelSettings settings, float deltaTime)
        {
            bool inHitstop = state.HitstopTicks > 0;
            float recoverRate = 1f / Mathf.Max(0.01f, settings.SquashRecoverSeconds);

            if (!(inHitstop && state.P1.WasHitInCurrentHitstop))
            {
                _p1Squash = Mathf.MoveTowards(_p1Squash, 0f, recoverRate * deltaTime);
            }

            if (!(inHitstop && state.P2.WasHitInCurrentHitstop))
            {
                _p2Squash = Mathf.MoveTowards(_p2Squash, 0f, recoverRate * deltaTime);
            }
        }

        private void SyncVisuals(
            MatchState state,
            FrameInput p1Input,
            FrameInput p2Input,
            FeelSettings settings,
            bool showDebugBoxes,
            float rawDeltaTime)
        {
            bool inHitstop = state.HitstopTicks > 0;
            bool inSuperFreeze = state.SuperFreezeTicks > 0;
            Material flashMat = _overlay != null ? _overlay.HitFlashMaterial : null;

            CapsuleVisualHelper.UpdateBlockShield(_p1BlockShield, state.P1, settings, inHitstop);
            CapsuleVisualHelper.UpdateBlockShield(_p2BlockShield, state.P2, settings, inHitstop);

            if (Use3DModels)
            {
                bool roundFinished = state.Phase == MatchPhase.RoundEnd || state.Phase == MatchPhase.MatchEnd;
                bool p1Won = roundFinished &&
                             state.RoundWinner == MatchWinner.Player1 &&
                             state.P2.Action != FighterAction.KoLaunched;
                bool p2Won = roundFinished &&
                             state.RoundWinner == MatchWinner.Player2 &&
                             state.P1.Action != FighterAction.KoLaunched;

                fighter1Model.UpdateFromState(state.P1, _p1LastHitStrength, _p1ExpectedHitstun, p1Won, inHitstop, inSuperFreeze, rawDeltaTime);
                fighter2Model.UpdateFromState(state.P2, _p2LastHitStrength, _p2ExpectedHitstun, p2Won, inHitstop, inSuperFreeze, rawDeltaTime);

                bool p1Flash = (inHitstop && state.P1.WasHitInCurrentHitstop) || SpecialSystem.IsInvulnerable(state.P1);
                bool p2Flash = (inHitstop && state.P2.WasHitInCurrentHitstop) || SpecialSystem.IsInvulnerable(state.P2);
                fighter1Model.SetHitFlash(p1Flash, flashMat);
                fighter2Model.SetHitFlash(p2Flash, flashMat);

                _p1Sword?.UpdateAttachedToHand(fighter1Model.RightHandBone, state.P1, settings, inHitstop);
                _p2Sword?.UpdateAttachedToHand(fighter2Model.RightHandBone, state.P2, settings, inHitstop);
            }
            else
            {
                CapsuleVisualHelper.ApplyCapsule(fighter1Visual, _fighter1Renderer, _fighter1BaseMat, flashMat, state.P1, _p1Squash, settings, inHitstop);
                CapsuleVisualHelper.ApplyCapsule(fighter2Visual, _fighter2Renderer, _fighter2BaseMat, flashMat, state.P2, _p2Squash, settings, inHitstop);

                BlockStance p1Guard = HitResolver.GetGuardStance(state.P1, p1Input, state.P2.X);
                BlockStance p2Guard = HitResolver.GetGuardStance(state.P2, p2Input, state.P1.X);
                _p1Sword?.UpdateFromState(state.P1, p1Guard, settings, inHitstop);
                _p2Sword?.UpdateFromState(state.P2, p2Guard, settings, inHitstop);
            }

            _overlay?.UpdateOverlay(state, showDebugBoxes);
        }

        private Material ResolveShieldMaterial()
        {
            if (blockShieldMaterial != null)
            {
                return blockShieldMaterial;
            }

            Shader shader = Shader.Find("Sprites/Default");
            _runtimeShieldMat = new Material(shader);
            Color cyan = new Color(0.55f, 0.90f, 1.0f, 0.85f);
            if (_runtimeShieldMat.HasProperty("_BaseColor")) _runtimeShieldMat.SetColor("_BaseColor", cyan);
            if (_runtimeShieldMat.HasProperty("_Color")) _runtimeShieldMat.SetColor("_Color", cyan);
            return _runtimeShieldMat;
        }

        private GameObject CreateShieldQuad(string name, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            MeshRenderer r = go.GetComponent<MeshRenderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            go.SetActive(false);
            return go;
        }

        private void SnapCamera(MatchState state)
        {
            if (cameraTransform == null)
            {
                return;
            }

            ArenaCameraPose pose = ComputeTargetCameraPose(state);
            _cameraCurrentPosition = pose.Position;
            _cameraCurrentLookAt = pose.LookAt;
            cameraTransform.position = _cameraCurrentPosition;
            cameraTransform.LookAt(_cameraCurrentLookAt);
        }

        private void UpdateCamera(MatchState state, CameraShake cameraShake, float deltaTime)
        {
            if (cameraTransform == null)
            {
                return;
            }

            ArenaCameraPose pose = ComputeTargetCameraPose(state);
            Vector3 targetPos = pose.Position;
            Vector3 targetLook = pose.LookAt;

            if (_specialEffects != null && _specialEffects.TryGetSuperCameraTarget(state, targetPos, out Vector3 zoomTarget))
            {
                targetPos = zoomTarget;
            }

            float t = 1f - Mathf.Exp(-cameraFollowSpeed * deltaTime);
            _cameraCurrentPosition = Vector3.Lerp(_cameraCurrentPosition, targetPos, t);
            _cameraCurrentLookAt = Vector3.Lerp(_cameraCurrentLookAt, targetLook, t);

            Vector3 shakeOffset = cameraShake != null ? cameraShake.SampleOffset(deltaTime) : Vector3.zero;
            cameraTransform.position = _cameraCurrentPosition + shakeOffset;
            cameraTransform.LookAt(_cameraCurrentLookAt + shakeOffset);
        }

        private ArenaCameraPose ComputeTargetCameraPose(MatchState state)
        {
            float fov = _mainCamera != null ? _mainCamera.fieldOfView : ArenaCameraMath.DefaultFovDeg;
            float aspect = _mainCamera != null && _mainCamera.aspect > 0.1f
                ? _mainCamera.aspect
                : ArenaCameraMath.DefaultAspect;

            return ArenaCameraMath.ComputePose(
                state.P1.X * UnitsToMeters,
                state.P1.Y * UnitsToMeters,
                state.P2.X * UnitsToMeters,
                state.P2.Y * UnitsToMeters,
                ArenaCameraMath.StageVisualHalfWidth,
                fov,
                aspect);
        }
    }
}
