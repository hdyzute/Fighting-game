using UniVRM10;
using UnityEngine;

namespace GamePK.Runtime
{
    /// <summary>
    /// Điều khiển VRM 1.0 SpringBone (tóc, vải) thuần hình ảnh ở LateUpdate:
    /// dừng khi hitstop/dừng tuyệt kỹ và đặt lại khi bắt đầu hiệp mới hoặc dịch chuyển tức thời.
    /// </summary>
    [DefaultExecutionOrder(11000)]
    public sealed class VrmSpringBoneController : MonoBehaviour
    {
        private const float TeleportThresholdSqr = 1.5f * 1.5f;

        [SerializeField] private bool springBonesEnabled = true;

        private Vrm10Instance _vrmInstance;
        private bool _initialized;
        private bool _frozen;
        private bool _pendingReset = true;
        private Vector3 _lastPosition;

        public bool SpringBonesEnabled => springBonesEnabled;

        public void Configure(bool enabledFlag)
        {
            springBonesEnabled = enabledFlag;
        }

        public void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _vrmInstance = GetComponentInChildren<Vrm10Instance>(true);
            if (_vrmInstance != null)
            {
                // Tự gọi Runtime.Process() ở LateUpdate để kiểm soát dừng khi hitstop / superfreeze.
                _vrmInstance.UpdateType = Vrm10Instance.UpdateTypes.None;
            }

            _lastPosition = transform.position;
            _pendingReset = true;
        }

        public void SetFrozen(bool frozen)
        {
            _frozen = frozen;
        }

        public void RequestReset()
        {
            _pendingReset = true;
        }

        public void Warmup()
        {
            EnsureInitialized();
            if (!springBonesEnabled || _vrmInstance == null || _vrmInstance.Vrm == null)
            {
                return;
            }

            Vrm10Runtime runtime = _vrmInstance.Runtime;
            if (runtime != null)
            {
                runtime.SpringBone?.Process(1f / 60f);
                runtime.SpringBone?.RestoreInitialTransform();
            }

            _pendingReset = false;
            _lastPosition = transform.position;
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void LateUpdate()
        {
            EnsureInitialized();
            if (!springBonesEnabled || _vrmInstance == null || _vrmInstance.Vrm == null)
            {
                return;
            }

            Vrm10Runtime runtime = _vrmInstance.Runtime;
            if (runtime == null)
            {
                return;
            }

            Vector3 currentPos = transform.position;
            bool teleported = (currentPos - _lastPosition).sqrMagnitude > TeleportThresholdSqr;

            if (_pendingReset || teleported)
            {
                runtime.SpringBone?.RestoreInitialTransform();
                _pendingReset = false;
                _lastPosition = currentPos;
                return;
            }

            if (_frozen)
            {
                _lastPosition = currentPos;
                return;
            }

            runtime.SpringBone?.Process(Mathf.Min(Time.deltaTime, 1f / 30f));
            _lastPosition = currentPos;
        }
    }
}
