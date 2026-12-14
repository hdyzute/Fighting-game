using UnityEngine;

namespace GamePK.Runtime
{
    /// <summary>
    /// Ghi đè góc xương ngón tay trái thành thế "kiếm chỉ" (ngón trỏ và giữa duỗi thẳng chụm lại,
    /// ngón áp út và út co vào lòng bàn tay, ngón cái đè lên) ở LateUpdate sau animation.
    /// Thuần hình ảnh, không ảnh hưởng logic chiến đấu.
    /// </summary>
    [DefaultExecutionOrder(11005)]
    public sealed class SwordFingerController : MonoBehaviour
    {
        [SerializeField] private bool swordFingerEnabled = true;

        private Animator _animator;
        private Transform _indexProximal;
        private Transform _indexIntermediate;
        private Transform _indexDistal;
        private Transform _middleProximal;
        private Transform _middleIntermediate;
        private Transform _middleDistal;
        private Transform _ringProximal;
        private Transform _ringIntermediate;
        private Transform _ringDistal;
        private Transform _littleProximal;
        private Transform _littleIntermediate;
        private Transform _littleDistal;
        private Transform _thumbProximal;
        private Transform _thumbIntermediate;
        private Transform _thumbDistal;
        private bool _initialized;

        public bool SwordFingerEnabled => swordFingerEnabled;

        public void Configure(bool enabledFlag)
        {
            swordFingerEnabled = enabledFlag;
        }

        public void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _animator = GetComponentInChildren<Animator>(true);
            if (_animator == null || _animator.avatar == null || !_animator.avatar.isHuman)
            {
                return;
            }

            _indexProximal = _animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
            _indexIntermediate = _animator.GetBoneTransform(HumanBodyBones.LeftIndexIntermediate);
            _indexDistal = _animator.GetBoneTransform(HumanBodyBones.LeftIndexDistal);
            _middleProximal = _animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            _middleIntermediate = _animator.GetBoneTransform(HumanBodyBones.LeftMiddleIntermediate);
            _middleDistal = _animator.GetBoneTransform(HumanBodyBones.LeftMiddleDistal);
            _ringProximal = _animator.GetBoneTransform(HumanBodyBones.LeftRingProximal);
            _ringIntermediate = _animator.GetBoneTransform(HumanBodyBones.LeftRingIntermediate);
            _ringDistal = _animator.GetBoneTransform(HumanBodyBones.LeftRingDistal);
            _littleProximal = _animator.GetBoneTransform(HumanBodyBones.LeftLittleProximal);
            _littleIntermediate = _animator.GetBoneTransform(HumanBodyBones.LeftLittleIntermediate);
            _littleDistal = _animator.GetBoneTransform(HumanBodyBones.LeftLittleDistal);
            _thumbProximal = _animator.GetBoneTransform(HumanBodyBones.LeftThumbProximal);
            _thumbIntermediate = _animator.GetBoneTransform(HumanBodyBones.LeftThumbIntermediate);
            _thumbDistal = _animator.GetBoneTransform(HumanBodyBones.LeftThumbDistal);
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void LateUpdate()
        {
            if (!swordFingerEnabled)
            {
                return;
            }

            EnsureInitialized();

            // VRoid VRM 1.0 tay trái: ngón chỉ hướng -X, lòng bàn tay hướng -Y, gập vào lòng bàn tay là xoay quanh +Z.
            SetLocalEuler(_indexProximal, 0f, -4f, 4f);
            SetLocalEuler(_indexIntermediate, 0f, 0f, 3f);
            SetLocalEuler(_indexDistal, 0f, 0f, 2f);

            SetLocalEuler(_middleProximal, 0f, 3f, 4f);
            SetLocalEuler(_middleIntermediate, 0f, 0f, 3f);
            SetLocalEuler(_middleDistal, 0f, 0f, 2f);

            SetLocalEuler(_ringProximal, 0f, 0f, 78f);
            SetLocalEuler(_ringIntermediate, 0f, 0f, 88f);
            SetLocalEuler(_ringDistal, 0f, 0f, 65f);

            SetLocalEuler(_littleProximal, 0f, 0f, 82f);
            SetLocalEuler(_littleIntermediate, 0f, 0f, 88f);
            SetLocalEuler(_littleDistal, 0f, 0f, 65f);

            SetLocalEuler(_thumbProximal, 28f, -42f, 32f);
            SetLocalEuler(_thumbIntermediate, 15f, -24f, 26f);
            SetLocalEuler(_thumbDistal, 8f, -12f, 22f);
        }

        private static void SetLocalEuler(Transform bone, float x, float y, float z)
        {
            if (bone != null)
            {
                bone.localRotation = Quaternion.Euler(x, y, z);
            }
        }
    }
}
