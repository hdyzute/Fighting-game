using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class FighterView : MonoBehaviour
    {
        private const float CameraMinX = -2.5f;
        private const float CameraMaxX = 2.5f;
        private const float BaseCapsuleWidth = 0.75f;
        private const float StandingCapsuleScaleY = 0.9f;  // Chiều cao 1,8 m
        private const float CrouchingCapsuleScaleY = 0.55f; // Chiều cao 1,1 m
        private const float UnitsToMeters = 1f / MatchState.UnitsPerMeter;

        [SerializeField] private Transform fighter1Visual;
        [SerializeField] private Transform fighter2Visual;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float cameraFollowSpeed = 10f;
        [SerializeField] private Material swordTrailMaterial;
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
        private Vector3 _cameraDefaultPosition;
        private Vector3 _cameraCurrentPosition;
        private bool _initialized;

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
            _p1Sword.Initialize("P1", new Color(0.20f, 0.65f, 1.0f, 1f), swordTrailMaterial);

            _p2Sword = gameObject.AddComponent<SwordVisual>();
            _p2Sword.Initialize("P2", new Color(1.0f, 0.25f, 0.22f, 1f), swordTrailMaterial);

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

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (cameraTransform != null)
            {
                _cameraDefaultPosition = cameraTransform.position;
                _cameraCurrentPosition = cameraTransform.position;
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
            _p1Sword?.ResetVisual();
            _p2Sword?.ResetVisual();
            _specialEffects?.ResetAll();

            SyncVisuals(state, default, default, settings, showDebugBoxes);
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
            SyncVisuals(state, p1Input, p2Input, settings, showDebugBoxes);
            UpdateCamera(state, cameraShake, rawDeltaTime);
            _specialEffects?.UpdateEffects(state, cameraTransform, rawDeltaTime);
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
            bool showDebugBoxes)
        {
            bool inHitstop = state.HitstopTicks > 0;

            ApplyFighterVisual(fighter1Visual, _fighter1Renderer, _fighter1BaseMat, _p1BlockShield, state.P1, _p1Squash, settings, inHitstop);
            ApplyFighterVisual(fighter2Visual, _fighter2Renderer, _fighter2BaseMat, _p2BlockShield, state.P2, _p2Squash, settings, inHitstop);

            BlockStance p1Guard = HitResolver.GetGuardStance(state.P1, p1Input, state.P2.X);
            BlockStance p2Guard = HitResolver.GetGuardStance(state.P2, p2Input, state.P1.X);

            _p1Sword?.UpdateFromState(state.P1, p1Guard, settings, inHitstop);
            _p2Sword?.UpdateFromState(state.P2, p2Guard, settings, inHitstop);
            _overlay?.UpdateOverlay(state, showDebugBoxes);
        }

        private void ApplyFighterVisual(
            Transform target,
            MeshRenderer renderer,
            Material baseMaterial,
            GameObject blockShield,
            FighterState fighter,
            float squash,
            FeelSettings settings,
            bool inHitstop)
        {
            if (target == null)
            {
                return;
            }

            float xMeters = fighter.X * UnitsToMeters;
            float yMeters = fighter.Y * UnitsToMeters;
            float facingSign = fighter.FacingRight ? 1f : -1f;
            bool isLow = fighter.Action == FighterAction.Crouching ||
                         fighter.Action == FighterAction.JumpSquat ||
                         (fighter.Action == FighterAction.Attacking && fighter.CurrentAttackStance == AttackStance.Crouching) ||
                         (fighter.Action == FighterAction.Blockstun && fighter.IsCrouchBlocking);

            if (fighter.Action == FighterAction.KnockedDown)
            {
                target.localScale = new Vector3(BaseCapsuleWidth, StandingCapsuleScaleY, BaseCapsuleWidth);
                target.rotation = Quaternion.Euler(0f, 0f, fighter.FacingRight ? 90f : -90f);
                target.position = new Vector3(xMeters, BaseCapsuleWidth * 0.5f, 0f);
            }
            else if (fighter.Action == FighterAction.Thrown)
            {
                // Nội suy vòng cung nhấc lên rồi rơi xuống đúng chỗ rơi ở tick cuối hoạt cảnh ném.
                float t = Mathf.Clamp01(fighter.ActionTick / (float)CombatConfig.ThrowAnimTicks);
                float arcX = Mathf.Lerp(fighter.ThrowStartX * UnitsToMeters, fighter.ThrowTargetX * UnitsToMeters, t);
                float arcY = Mathf.Sin(t * Mathf.PI) * 1.45f;
                float spinDir = fighter.ThrowBackward ? -facingSign : facingSign;
                target.localScale = new Vector3(BaseCapsuleWidth, StandingCapsuleScaleY, BaseCapsuleWidth);
                target.rotation = Quaternion.Euler(0f, 0f, -spinDir * Mathf.Lerp(0f, 90f, t));
                target.position = new Vector3(arcX, arcY + Mathf.Lerp(StandingCapsuleScaleY, BaseCapsuleWidth * 0.5f, t), 0f);
            }
            else
            {
                float baseScaleY = isLow ? CrouchingCapsuleScaleY : StandingCapsuleScaleY;

                float scaleX = BaseCapsuleWidth;
                float scaleY = baseScaleY;
                float scaleZ = BaseCapsuleWidth;
                float forwardLeanOffset = 0f;

                if (squash > 0.001f)
                {
                    scaleX = BaseCapsuleWidth * (1f - squash);
                    scaleY = baseScaleY * (1f + squash * 0.5f);
                    scaleZ = BaseCapsuleWidth * (1f + squash * 0.35f);
                }
                else if (AttackSystem.GetPhase(fighter) == AttackPhase.Active)
                {
                    float stretch = settings.ActiveStretchPercent;
                    scaleX = BaseCapsuleWidth * (1f + stretch);
                    scaleY = baseScaleY * (1f - stretch * 0.25f);
                    forwardLeanOffset = facingSign * 0.06f;
                }
                else if (fighter.Action == FighterAction.ThrowAttempt &&
                         fighter.ActionTick >= CombatConfig.ThrowStartup &&
                         fighter.ActionTick <= CombatConfig.ThrowStartup + CombatConfig.ThrowActive - 1)
                {
                    forwardLeanOffset = facingSign * 0.14f;
                }
                else if (fighter.Action == FighterAction.Throwing)
                {
                    float t = Mathf.Clamp01(fighter.ActionTick / (float)CombatConfig.ThrowAnimTicks);
                    float dir = fighter.ThrowBackward ? -facingSign : facingSign;
                    forwardLeanOffset = dir * Mathf.Sin(t * Mathf.PI) * 0.18f;
                }

                target.localScale = new Vector3(scaleX, scaleY, scaleZ);

                float visualOffsetY = 0f;
                if (fighter.Action == FighterAction.KoLaunched)
                {
                    float tumbleDeg = Mathf.Clamp(fighter.ActionTick * 4.5f, 0f, 85f);
                    target.rotation = Quaternion.Euler(0f, 0f, fighter.FacingRight ? tumbleDeg : -tumbleDeg);
                }
                else if (fighter.Action == FighterAction.Attacking &&
                         fighter.CurrentMoveKind == MoveKind.SpecialRush &&
                         fighter.CurrentMove != null &&
                         fighter.ActionTick >= fighter.CurrentMove.ForwardStartTick &&
                         fighter.ActionTick <= fighter.CurrentMove.ForwardEndTick)
                {
                    target.rotation = Quaternion.Euler(0f, 0f, -facingSign * 24f);
                }
                else if (fighter.Action == FighterAction.Attacking &&
                         fighter.CurrentMoveKind == MoveKind.SpecialAntiAir &&
                         fighter.CurrentMove != null)
                {
                    float riseT = Mathf.Clamp01(fighter.ActionTick / (float)(fighter.CurrentMove.ActiveEndTick + 6));
                    visualOffsetY = Mathf.Sin(riseT * Mathf.PI) * 0.85f;
                    target.rotation = Quaternion.Euler(0f, 0f, -facingSign * 10f);
                }
                else
                {
                    target.rotation = Quaternion.identity;
                }

                target.position = new Vector3(xMeters + forwardLeanOffset, yMeters + visualOffsetY + scaleY, 0f);
            }

            if (renderer != null && _overlay != null)
            {
                bool flashWhite = (inHitstop && fighter.WasHitInCurrentHitstop) || SpecialSystem.IsInvulnerable(fighter);
                renderer.sharedMaterial = flashWhite ? _overlay.HitFlashMaterial : baseMaterial;
            }

            if (blockShield != null)
            {
                bool showShield = inHitstop && fighter.WasBlockedInCurrentHitstop;
                blockShield.SetActive(showShield);
                if (showShield)
                {
                    float shieldW = settings.BlockShieldWidth > 0f ? settings.BlockShieldWidth : 0.25f;
                    float shieldH = settings.BlockShieldHeight > 0f ? settings.BlockShieldHeight : 1.25f;
                    if (isLow) shieldH *= 0.72f;
                    float shieldCenterY = yMeters + (isLow ? 0.58f : 0.95f);

                    blockShield.transform.position = new Vector3(xMeters + facingSign * 0.52f, shieldCenterY, -0.30f);
                    blockShield.transform.localScale = new Vector3(shieldW, shieldH, 1f);
                }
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

        private void SnapCamera(MatchState state)
        {
            if (cameraTransform == null)
            {
                return;
            }

            _cameraCurrentPosition = new Vector3(ComputeTargetCameraX(state), _cameraDefaultPosition.y, _cameraDefaultPosition.z);
            cameraTransform.position = _cameraCurrentPosition;
        }

        private void UpdateCamera(MatchState state, CameraShake cameraShake, float deltaTime)
        {
            if (cameraTransform == null)
            {
                return;
            }

            Vector3 normalTarget = new Vector3(ComputeTargetCameraX(state), _cameraDefaultPosition.y, _cameraDefaultPosition.z);
            Vector3 targetPos = normalTarget;
            if (_specialEffects != null && _specialEffects.TryGetSuperCameraTarget(state, normalTarget, out Vector3 zoomTarget))
            {
                targetPos = zoomTarget;
            }

            float t = 1f - Mathf.Exp(-cameraFollowSpeed * deltaTime);
            _cameraCurrentPosition = Vector3.Lerp(_cameraCurrentPosition, targetPos, t);

            Vector3 shakeOffset = cameraShake != null ? cameraShake.SampleOffset(deltaTime) : Vector3.zero;
            cameraTransform.position = _cameraCurrentPosition + shakeOffset;
        }

        private static float ComputeTargetCameraX(MatchState state)
        {
            float midpointMeters = ((state.P1.X + state.P2.X) * 0.5f) * UnitsToMeters;
            return Mathf.Clamp(midpointMeters, CameraMinX, CameraMaxX);
        }
    }
}
