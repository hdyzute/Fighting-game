using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class FighterView : MonoBehaviour
    {
        private static readonly Color P1CapsuleBaseColor = new Color(0.15f, 0.45f, 0.95f, 1f);
        private static readonly Color P2CapsuleBaseColor = new Color(0.92f, 0.22f, 0.22f, 1f);
        private static readonly Color HitFlashTint = new Color(1.0f, 0.86f, 0.68f, 1f);
        private static readonly Color SuperFlashTint = new Color(0.38f, 0.96f, 1.35f, 1f);

        [SerializeField] private Transform fighter1Visual;
        [SerializeField] private Transform fighter2Visual;
        [SerializeField] private CharacterAnimatorDriver fighter1Model;
        [SerializeField] private CharacterAnimatorDriver fighter2Model;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float cameraFollowSpeed = 10f;
        [SerializeField] private Material swordTrailMaterial;
        [SerializeField] private Material p1SwordBladeMaterial;
        [SerializeField] private Material p2SwordBladeMaterial;
        [SerializeField] private Material jianBladeMaterial;
        [SerializeField] private Material jianGuardMaterial;
        [SerializeField] private Material jianGripMaterial;
        [SerializeField] private Material jianTasselMaterial;
        [SerializeField] private Material blockShieldMaterial;

        private readonly ArenaCameraRig _cameraRig = new ArenaCameraRig();
        private CombatVisualOverlay _overlay;
        private SpecialEffectsView _specialEffects;
        private SwordVisual _p1Sword;
        private SwordVisual _p2Sword;
        private GameObject _p1BlockShield;
        private GameObject _p2BlockShield;
        private Material _runtimeShieldMat;
        private MeshRenderer _fighter1Renderer;
        private MeshRenderer _fighter2Renderer;
        private MaterialPropertyBlock _p1CapsuleBlock;
        private MaterialPropertyBlock _p2CapsuleBlock;

        private float _p1Squash;
        private float _p2Squash;
        private AttackStrength _p1LastHitStrength = AttackStrength.Light;
        private AttackStrength _p2LastHitStrength = AttackStrength.Light;
        private int _p1ExpectedHitstun = 14;
        private int _p2ExpectedHitstun = 14;
        private bool _use3DModels = true;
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
            _p1CapsuleBlock = new MaterialPropertyBlock();
            _p2CapsuleBlock = new MaterialPropertyBlock();

            _p1Sword = gameObject.AddComponent<SwordVisual>();
            if (fighter1Model != null && fighter1Model.UseJianSword && jianBladeMaterial != null)
            {
                _p1Sword.InitializeJian("P1", new Color(0.32f, 0.84f, 1.0f, 1f), swordTrailMaterial,
                    jianBladeMaterial, jianGuardMaterial, jianGripMaterial, jianTasselMaterial);
            }
            else
            {
                _p1Sword.Initialize("P1", new Color(0.32f, 0.84f, 1.0f, 1f), swordTrailMaterial, p1SwordBladeMaterial);
            }

            _p2Sword = gameObject.AddComponent<SwordVisual>();
            if (fighter2Model != null && fighter2Model.UseJianSword && jianBladeMaterial != null)
            {
                _p2Sword.InitializeJian("P2", new Color(1.0f, 0.42f, 0.22f, 1f), swordTrailMaterial,
                    jianBladeMaterial, jianGuardMaterial, jianGripMaterial, jianTasselMaterial);
            }
            else
            {
                _p2Sword.Initialize("P2", new Color(1.0f, 0.42f, 0.22f, 1f), swordTrailMaterial, p2SwordBladeMaterial);
            }

            Material shieldMat = ResolveShieldMaterial();
            _p1BlockShield = CreateShieldQuad("P1_BlockShield", shieldMat);
            _p2BlockShield = CreateShieldQuad("P2_BlockShield", shieldMat);

            if (fighter1Visual != null)
            {
                _fighter1Renderer = fighter1Visual.GetComponent<MeshRenderer>();
            }

            if (fighter2Visual != null)
            {
                _fighter2Renderer = fighter2Visual.GetComponent<MeshRenderer>();
            }

            fighter1Model?.EnsureInitialized();
            fighter2Model?.EnsureInitialized();
            ApplyVisualModeActiveState();

            _cameraRig.Initialize(cameraTransform);
            cameraTransform = _cameraRig.CameraTransform;
        }

        public Vector3 GetP1RightHandPosition()
        {
            if (fighter1Model != null && fighter1Model.RightHandBone != null)
            {
                return fighter1Model.RightHandBone.position;
            }

            return fighter1Model != null ? fighter1Model.transform.position + Vector3.up * 1.25f : Vector3.up * 1.25f;
        }

        public void WarmupEffects()
        {
            EnsureInitialized();
            fighter1Model?.WarmupClips();
            fighter2Model?.WarmupClips();
            _specialEffects?.Warmup();
            _p1Sword?.WarmupTrail();
            _p2Sword?.WarmupTrail();
            _overlay?.Warmup();

            // Vẽ trước 1 khung để biên dịch PSO/shader nhân vật VRM và tải texture trước khung gameplay đầu tiên.
            Camera mainCam = _cameraRig.CameraTransform != null
                ? _cameraRig.CameraTransform.GetComponent<Camera>()
                : Camera.main;
            if (mainCam != null)
            {
                mainCam.Render();
            }

            System.GC.Collect();
        }

        private void OnDestroy()
        {
            _overlay?.Dispose();
            _specialEffects?.Dispose();
            if (_p1BlockShield != null) Destroy(_p1BlockShield);
            if (_p2BlockShield != null) Destroy(_p2BlockShield);
            if (_runtimeShieldMat != null) Destroy(_runtimeShieldMat);
        }

        public void SetCaptureCameraOverride(Vector3? position, Vector3? lookAt)
        {
            EnsureInitialized();
            _cameraRig.SetCameraOverride(position, lookAt);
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
            _cameraRig.Reset(state);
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
            _cameraRig.UpdateCamera(state, cameraShake, cameraFollowSpeed, rawDeltaTime);
            _specialEffects?.UpdateEffects(state, _cameraRig.CameraTransform, rawDeltaTime);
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

                ApplyModelFlash(fighter1Model, state.P1, inHitstop);
                ApplyModelFlash(fighter2Model, state.P2, inHitstop);
                _p1Sword?.SetHitFlash(fighter1Model.CurrentFlashAmount, fighter1Model.CurrentFlashColor);
                _p2Sword?.SetHitFlash(fighter2Model.CurrentFlashAmount, fighter2Model.CurrentFlashColor);

                _p1Sword?.UpdateAttachedToHand(
                    fighter1Model.RightHandBone,
                    state.P1,
                    settings,
                    inHitstop,
                    fighter1Model.SwordLocalOffset,
                    fighter1Model.SwordLocalRotation);
                _p2Sword?.UpdateAttachedToHand(
                    fighter2Model.RightHandBone,
                    state.P2,
                    settings,
                    inHitstop,
                    fighter2Model.SwordLocalOffset,
                    fighter2Model.SwordLocalRotation);
            }
            else
            {
                CapsuleVisualHelper.ApplyCapsule(fighter1Visual, _fighter1Renderer, _p1CapsuleBlock, P1CapsuleBaseColor, state.P1, _p1Squash, settings, inHitstop);
                CapsuleVisualHelper.ApplyCapsule(fighter2Visual, _fighter2Renderer, _p2CapsuleBlock, P2CapsuleBaseColor, state.P2, _p2Squash, settings, inHitstop);

                BlockStance p1Guard = HitResolver.GetGuardStance(state.P1, p1Input, state.P2.X);
                BlockStance p2Guard = HitResolver.GetGuardStance(state.P2, p2Input, state.P1.X);
                _p1Sword?.UpdateFromState(state.P1, p1Guard, settings, inHitstop);
                _p2Sword?.UpdateFromState(state.P2, p2Guard, settings, inHitstop);
            }

            _overlay?.UpdateOverlay(state, showDebugBoxes);
        }

        private static void ApplyModelFlash(CharacterAnimatorDriver model, FighterState fighter, bool inHitstop)
        {
            if (inHitstop && fighter.WasHitInCurrentHitstop)
            {
                model.SetHitFlash(0.62f, HitFlashTint);
            }
            else if (SpecialSystem.IsInvulnerable(fighter))
            {
                model.SetHitFlash(0.50f, SuperFlashTint);
            }
            else
            {
                model.SetHitFlash(0f, Color.white);
            }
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
    }
}
