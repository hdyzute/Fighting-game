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

        private CombatVisualOverlay _overlay;
        private SwordVisual _p1Sword;
        private SwordVisual _p2Sword;
        private MeshRenderer _fighter1Renderer;
        private MeshRenderer _fighter2Renderer;
        private Material _fighter1BaseMat;
        private Material _fighter2BaseMat;

        private float _p1Squash;
        private float _p2Squash;
        private Vector3 _cameraBasePosition;
        private bool _initialized;

        public void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _overlay = new CombatVisualOverlay();

            _p1Sword = gameObject.AddComponent<SwordVisual>();
            _p1Sword.Initialize("P1", new Color(0.20f, 0.65f, 1.0f, 1f), swordTrailMaterial);

            _p2Sword = gameObject.AddComponent<SwordVisual>();
            _p2Sword.Initialize("P2", new Color(1.0f, 0.25f, 0.22f, 1f), swordTrailMaterial);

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
                _cameraBasePosition = cameraTransform.position;
            }
        }

        private void OnDestroy()
        {
            _overlay?.Dispose();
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

            SyncVisuals(state, settings, showDebugBoxes);
            SnapCamera(state);
        }

        public void UpdateView(
            MatchState state,
            FeelSettings settings,
            bool showDebugBoxes,
            CameraShake cameraShake,
            float rawDeltaTime)
        {
            EnsureInitialized();
            UpdateSquashRecovery(state, settings, rawDeltaTime);
            SyncVisuals(state, settings, showDebugBoxes);
            UpdateCamera(state, cameraShake, rawDeltaTime);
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

        private void SyncVisuals(MatchState state, FeelSettings settings, bool showDebugBoxes)
        {
            bool inHitstop = state.HitstopTicks > 0;

            ApplyFighterVisual(fighter1Visual, _fighter1Renderer, _fighter1BaseMat, state.P1, _p1Squash, settings, inHitstop);
            ApplyFighterVisual(fighter2Visual, _fighter2Renderer, _fighter2BaseMat, state.P2, _p2Squash, settings, inHitstop);

            _p1Sword?.UpdateFromState(state.P1, settings, inHitstop);
            _p2Sword?.UpdateFromState(state.P2, settings, inHitstop);
            _overlay?.UpdateOverlay(state, showDebugBoxes);
        }

        private void ApplyFighterVisual(
            Transform target,
            MeshRenderer renderer,
            Material baseMaterial,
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

            if (fighter.Action == FighterAction.KnockedDown)
            {
                target.localScale = new Vector3(BaseCapsuleWidth, StandingCapsuleScaleY, BaseCapsuleWidth);
                target.rotation = Quaternion.Euler(0f, 0f, fighter.FacingRight ? 90f : -90f);
                target.position = new Vector3(xMeters, BaseCapsuleWidth * 0.5f, 0f);
            }
            else
            {
                bool isLow = fighter.Action == FighterAction.Crouching || fighter.Action == FighterAction.JumpSquat;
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

                target.localScale = new Vector3(scaleX, scaleY, scaleZ);

                if (fighter.Action == FighterAction.KoLaunched)
                {
                    float tumbleDeg = Mathf.Clamp(fighter.ActionTick * 4.5f, 0f, 85f);
                    target.rotation = Quaternion.Euler(0f, 0f, fighter.FacingRight ? tumbleDeg : -tumbleDeg);
                }
                else
                {
                    target.rotation = Quaternion.identity;
                }

                target.position = new Vector3(xMeters + forwardLeanOffset, yMeters + scaleY, 0f);
            }

            if (renderer != null && _overlay != null)
            {
                bool flashWhite = inHitstop && fighter.WasHitInCurrentHitstop;
                renderer.sharedMaterial = flashWhite ? _overlay.HitFlashMaterial : baseMaterial;
            }
        }

        private void SnapCamera(MatchState state)
        {
            if (cameraTransform == null)
            {
                return;
            }

            _cameraBasePosition.x = ComputeTargetCameraX(state);
            cameraTransform.position = _cameraBasePosition;
        }

        private void UpdateCamera(MatchState state, CameraShake cameraShake, float deltaTime)
        {
            if (cameraTransform == null)
            {
                return;
            }

            float targetX = ComputeTargetCameraX(state);
            float t = 1f - Mathf.Exp(-cameraFollowSpeed * deltaTime);
            _cameraBasePosition.x = Mathf.Lerp(_cameraBasePosition.x, targetX, t);

            Vector3 shakeOffset = cameraShake != null ? cameraShake.SampleOffset(deltaTime) : Vector3.zero;
            cameraTransform.position = _cameraBasePosition + shakeOffset;
        }

        private static float ComputeTargetCameraX(MatchState state)
        {
            float midpointMeters = ((state.P1.X + state.P2.X) * 0.5f) * UnitsToMeters;
            return Mathf.Clamp(midpointMeters, CameraMinX, CameraMaxX);
        }
    }
}
