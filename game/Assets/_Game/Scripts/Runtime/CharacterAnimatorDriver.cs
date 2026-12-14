using GamePK.Combat;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GamePK.Runtime
{
    public sealed class CharacterAnimatorDriver : MonoBehaviour
    {
        private const int BlendDurationTicks = 4;
        private const float UnitsToMeters = 1f / MatchState.UnitsPerMeter;
        private const float CameraTurnOffsetDeg = 15f;

        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

        [SerializeField] private FighterAnimationSet animationSet;
        [SerializeField] private Animator targetAnimator;
        [SerializeField] private Vector3 swordLocalOffset = new Vector3(0.015f, 0.085f, -0.02f);
        [SerializeField] private Vector3 swordLocalEulerAngles = new Vector3(-90f, 0f, 0f);
        [SerializeField] private float modelYawOffsetDeg;
        [SerializeField] private bool useJianSword;

        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable _currentPlayable;
        private AnimationClipPlayable _previousPlayable;
        private bool _graphInitialized;

        private AnimationSlot _activeSlot = AnimationSlot.Idle;
        private AnimationClip _activeClip;
        private FighterAction _lastAction = FighterAction.Standing;
        private MoveData _lastMove;
        private int _lastActionTick = -1;
        private int _blendTicksRemaining;
        private float _loopSeconds;

        private Renderer[] _renderers;
        private MaterialPropertyBlock _flashBlock;
        private VrmSpringBoneController _springBoneController;
        private float _lastFlashAmount = -1f;
        private Color _lastFlashColor;
        private bool _failed;
        private bool _errorLogged;

        public Transform RightHandBone { get; private set; }
        public Vector3 SwordLocalOffset => swordLocalOffset;
        public Quaternion SwordLocalRotation => Quaternion.Euler(swordLocalEulerAngles);
        public float ModelYawOffsetDeg => modelYawOffsetDeg;
        public bool UseJianSword => useJianSword;
        public float CurrentFlashAmount => _lastFlashAmount > 0f ? _lastFlashAmount : 0f;
        public Color CurrentFlashColor => _lastFlashColor;
        public bool HasValidGraph => _graphInitialized && _graph.IsValid();
        public bool IsOperational => HasValidGraph && !_failed;

        public void EnsureInitialized()
        {
            if (_graphInitialized || _failed)
            {
                return;
            }

            if (targetAnimator == null)
            {
                targetAnimator = GetComponentInChildren<Animator>();
            }

            if (targetAnimator == null)
            {
                FailOnce($"[CharacterAnimatorDriver] '{name}' missing Animator component; falling back to capsule.");
                return;
            }

            if (targetAnimator.avatar == null || !targetAnimator.avatar.isHuman)
            {
                FailOnce($"[CharacterAnimatorDriver] '{name}' Animator has missing or non-Humanoid Avatar; falling back to capsule.");
                return;
            }

            if (animationSet == null || animationSet.Resolve(AnimationSlot.Idle)?.Clip == null)
            {
                FailOnce($"[CharacterAnimatorDriver] '{name}' missing animationSet or Idle clip; falling back to capsule.");
                return;
            }

            targetAnimator.applyRootMotion = false;
            targetAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            RightHandBone = targetAnimator.GetBoneTransform(HumanBodyBones.RightHand);

            _renderers = GetComponentsInChildren<Renderer>(true);
            _flashBlock = new MaterialPropertyBlock();
            _springBoneController = GetComponent<VrmSpringBoneController>();
            _springBoneController?.EnsureInitialized();
            SetHitFlash(0f, Color.white);

            _graph = PlayableGraph.Create(name + "_AnimGraph");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);

            AnimationPlayableOutput output = AnimationPlayableOutput.Create(_graph, "Animation", targetAnimator);
            _mixer = AnimationMixerPlayable.Create(_graph, 2);
            output.SetSourcePlayable(_mixer);

            _graphInitialized = true;
            _activeClip = null;
            _lastAction = FighterAction.Standing;
            _lastMove = null;
            _lastActionTick = -1;
            _blendTicksRemaining = 0;
            _loopSeconds = 0f;
        }

        private void OnDestroy()
        {
            if (_graphInitialized && _graph.IsValid())
            {
                _graph.Destroy();
            }

            _graphInitialized = false;
        }

        public void ResetDriver()
        {
            EnsureInitialized();
            _lastAction = FighterAction.Standing;
            _lastMove = null;
            _lastActionTick = -1;
            _blendTicksRemaining = 0;
            _loopSeconds = 0f;
            _springBoneController?.RequestReset();
            SetHitFlash(0f, Color.white);
        }

        public void WarmupClips()
        {
            EnsureInitialized();
            if (!HasValidGraph || animationSet == null || animationSet.Bindings == null)
            {
                return;
            }

            // Đánh giá trước từng clip Humanoid một lần lúc khởi tạo để Unity gắn xương/muscle sẵn trước khung 1.
            AnimationClip restoreClip = _activeClip;
            for (int i = 0; i < animationSet.Bindings.Length; i++)
            {
                AnimationBinding b = animationSet.Bindings[i];
                if (b == null || b.Clip == null) continue;
                SwitchClip(b.Clip, false);
                _currentPlayable.SetTime(0.0);
                _mixer.SetInputWeight(0, 1f);
                _mixer.SetInputWeight(1, 0f);
                _graph.Evaluate(0f);
            }

            if (restoreClip != null)
            {
                SwitchClip(restoreClip, false);
                _currentPlayable.SetTime(0.0);
                _mixer.SetInputWeight(0, 1f);
                _mixer.SetInputWeight(1, 0f);
                _graph.Evaluate(0f);
            }
            else
            {
                _activeClip = null;
            }

            // Khởi tạo trước VRM SpringBone và hệ thống job trước khung 1 để tránh giật lần đầu.
            _springBoneController?.Warmup();
        }

        public void UpdateFromState(
            FighterState fighter,
            AttackStrength lastHitStrength,
            int expectedHitstunTicks,
            bool isRoundWinner,
            bool inHitstop,
            bool inSuperFreeze,
            float rawDeltaTime)
        {
            EnsureInitialized();
            if (!HasValidGraph)
            {
                return;
            }

            ApplyRootTransform(fighter);

            AnimationSlot slot = AnimationStateResolver.ResolveSlot(fighter, lastHitStrength, isRoundWinner);
            AnimationBinding binding = animationSet != null ? animationSet.Resolve(slot) : null;
            if (binding == null || binding.Clip == null)
            {
                return;
            }

            bool moveRestarted = fighter.Action == FighterAction.Attacking &&
                                 (!ReferenceEquals(fighter.CurrentMove, _lastMove) || fighter.ActionTick < _lastActionTick);
            bool slotChanged = slot != _activeSlot || !ReferenceEquals(binding.Clip, _activeClip) || moveRestarted;

            if (slotChanged)
            {
                bool allowBlend = _activeClip != null &&
                                  AnimationStateResolver.ShouldBlendTransition(_lastAction, fighter.Action);
                SwitchClip(binding.Clip, allowBlend);
                _activeSlot = slot;
                _activeClip = binding.Clip;
                if (binding.Loop)
                {
                    _loopSeconds = 0f;
                }
            }

            bool frozen = inHitstop || inSuperFreeze;
            _springBoneController?.SetFrozen(frozen || rawDeltaTime <= 0f);
            if (!frozen)
            {
                _loopSeconds += rawDeltaTime;
                if (_blendTicksRemaining > 0 && fighter.ActionTick != _lastActionTick)
                {
                    _blendTicksRemaining--;
                }
            }

            float clipTime = AnimationTimeMapper.MapStateTime(fighter, slot, binding, expectedHitstunTicks, _loopSeconds);
            if (_currentPlayable.IsValid())
            {
                _currentPlayable.SetTime(clipTime);
            }

            UpdateBlendWeights();
            _graph.Evaluate(0f);

            _lastAction = fighter.Action;
            _lastMove = fighter.CurrentMove;
            _lastActionTick = fighter.ActionTick;
        }

        public void SetHitFlash(float amount, Color flashColor)
        {
            if (_renderers == null || _flashBlock == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(amount);
            if (Mathf.Approximately(clamped, _lastFlashAmount) && flashColor == _lastFlashColor)
            {
                return;
            }

            _lastFlashAmount = clamped;
            _lastFlashColor = flashColor;
            _flashBlock.SetFloat(FlashAmountId, clamped);
            _flashBlock.SetColor(FlashColorId, flashColor);

            for (int r = 0; r < _renderers.Length; r++)
            {
                Renderer renderer = _renderers[r];
                if (renderer != null)
                {
                    renderer.SetPropertyBlock(_flashBlock);
                }
            }
        }

        private void ApplyRootTransform(FighterState fighter)
        {
            float xMeters = fighter.X * UnitsToMeters;
            float yMeters = fighter.Y * UnitsToMeters;

            if (fighter.Action == FighterAction.Thrown)
            {
                float t = Mathf.Clamp01(fighter.ActionTick / (float)CombatConfig.ThrowAnimTicks);
                float arcX = Mathf.Lerp(fighter.ThrowStartX * UnitsToMeters, fighter.ThrowTargetX * UnitsToMeters, t);
                float arcY = Mathf.Sin(t * Mathf.PI) * 1.15f;
                transform.position = new Vector3(arcX, arcY, 0f);
            }
            else
            {
                float visualLiftY = 0f;
                if (fighter.Action == FighterAction.Attacking &&
                    fighter.CurrentMoveKind == MoveKind.SpecialAntiAir &&
                    fighter.CurrentMove != null)
                {
                    float riseT = Mathf.Clamp01(fighter.ActionTick / (float)(fighter.CurrentMove.ActiveEndTick + 6));
                    visualLiftY = Mathf.Sin(riseT * Mathf.PI) * 0.75f;
                }

                transform.position = new Vector3(xMeters, yMeters + visualLiftY, 0f);
            }

            // Quay mặt về đối thủ (±90° quanh Y) cộng thêm 15° hướng về phía camera (-Z) và góc bù gốc của model.
            float yawDeg = (fighter.FacingRight ? (90f + CameraTurnOffsetDeg) : (-90f - CameraTurnOffsetDeg)) + modelYawOffsetDeg;
            transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
        }

        private void SwitchClip(AnimationClip newClip, bool allowBlend)
        {
            if (_previousPlayable.IsValid())
            {
                _graph.Disconnect(_mixer, 1);
                _previousPlayable.Destroy();
            }

            if (allowBlend && _currentPlayable.IsValid())
            {
                _graph.Disconnect(_mixer, 0);
                _previousPlayable = _currentPlayable;
                _graph.Connect(_previousPlayable, 0, _mixer, 1);
                _blendTicksRemaining = BlendDurationTicks;
            }
            else
            {
                if (_currentPlayable.IsValid())
                {
                    _graph.Disconnect(_mixer, 0);
                    _currentPlayable.Destroy();
                }

                _previousPlayable = default;
                _blendTicksRemaining = 0;
            }

            _currentPlayable = AnimationClipPlayable.Create(_graph, newClip);
            _currentPlayable.SetApplyFootIK(false);
            _currentPlayable.SetApplyPlayableIK(false);
            _currentPlayable.SetSpeed(0.0);
            _graph.Connect(_currentPlayable, 0, _mixer, 0);
        }

        private void UpdateBlendWeights()
        {
            if (_previousPlayable.IsValid() && _blendTicksRemaining > 0)
            {
                float prevWeight = (float)_blendTicksRemaining / BlendDurationTicks;
                _mixer.SetInputWeight(0, 1f - prevWeight);
                _mixer.SetInputWeight(1, prevWeight);
            }
            else
            {
                _mixer.SetInputWeight(0, 1f);
                _mixer.SetInputWeight(1, 0f);
                if (_previousPlayable.IsValid())
                {
                    _graph.Disconnect(_mixer, 1);
                    _previousPlayable.Destroy();
                    _previousPlayable = default;
                }
            }
        }

        private void FailOnce(string message)
        {
            _failed = true;
            if (!_errorLogged)
            {
                _errorLogged = true;
                Debug.LogError(message, this);
            }
        }
    }
}
