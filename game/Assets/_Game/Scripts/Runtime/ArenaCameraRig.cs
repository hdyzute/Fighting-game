using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    internal sealed class ArenaCameraRig
    {
        private const float UnitsToMeters = 1f / MatchState.UnitsPerMeter;

        private Transform _cameraTransform;
        private Camera _mainCamera;
        private Vector3 _currentPosition;
        private Vector3 _currentLookAt;
        private ArenaCameraPose _lastSuperPose;
        private int _superReturnTicksRemaining;
        private int _lastCameraStateTick = -1;
        private bool _hasOverride;
        private Vector3 _overridePos;
        private Vector3 _overrideLookAt;

        public Transform CameraTransform => _cameraTransform;

        public void SetCameraOverride(Vector3? position, Vector3? lookAt)
        {
            _hasOverride = position.HasValue && lookAt.HasValue;
            if (_hasOverride)
            {
                _overridePos = position.Value;
                _overrideLookAt = lookAt.Value;
                if (_cameraTransform != null)
                {
                    _cameraTransform.position = _overridePos;
                    _cameraTransform.LookAt(_overrideLookAt);
                }
            }
        }

        public void Initialize(Transform cameraTransform)
        {
            _cameraTransform = cameraTransform != null ? cameraTransform : (Camera.main != null ? Camera.main.transform : null);
            if (_cameraTransform != null)
            {
                _mainCamera = _cameraTransform.GetComponent<Camera>();
                _currentPosition = _cameraTransform.position;
                _currentLookAt = new Vector3(0f, ArenaCameraMath.LookAtBaseY, 0f);
            }
        }

        public void Reset(MatchState state)
        {
            _superReturnTicksRemaining = 0;
            _lastCameraStateTick = state.Tick;
            Snap(state);
        }

        public void Snap(MatchState state)
        {
            if (_cameraTransform == null)
            {
                return;
            }

            ArenaCameraPose pose = ComputeNormalPose(state);
            _currentPosition = pose.Position;
            _currentLookAt = pose.LookAt;
            _cameraTransform.position = _currentPosition;
            _cameraTransform.LookAt(_currentLookAt);
        }

        public void UpdateCamera(MatchState state, CameraShake cameraShake, float followSpeed, float deltaTime)
        {
            if (_cameraTransform == null)
            {
                return;
            }

            if (_hasOverride)
            {
                _cameraTransform.position = _overridePos;
                _cameraTransform.LookAt(_overrideLookAt);
                return;
            }

            ArenaCameraPose normalPose = ComputeNormalPose(state);
            bool inSuperFreeze = state.SuperFreezeTicks > 0 && state.SuperFreezeCaster != 0;
            ArenaCameraPose superPose = inSuperFreeze ? ComputeSuperPose(state) : _lastSuperPose;

            int ticksElapsed = state.Tick > _lastCameraStateTick ? Mathf.Min(state.Tick - _lastCameraStateTick, 4) : 0;
            _lastCameraStateTick = state.Tick;

            ArenaCameraPose targetPose = normalPose;
            bool inSuperReturn = false;

            if (inSuperFreeze)
            {
                targetPose = ArenaCameraMath.AdvanceSuperReturn(
                    ref _lastSuperPose,
                    normalPose,
                    true,
                    superPose,
                    ref _superReturnTicksRemaining);
            }
            else if (_superReturnTicksRemaining > 0)
            {
                inSuperReturn = true;
                int steps = Mathf.Max(1, ticksElapsed);
                for (int s = 0; s < steps; s++)
                {
                    targetPose = ArenaCameraMath.AdvanceSuperReturn(
                        ref _lastSuperPose,
                        normalPose,
                        false,
                        superPose,
                        ref _superReturnTicksRemaining);
                }
            }

            if (inSuperReturn)
            {
                _currentPosition = targetPose.Position;
                _currentLookAt = targetPose.LookAt;
            }
            else
            {
                float speed = inSuperFreeze ? 24f : followSpeed;
                float t = 1f - Mathf.Exp(-speed * deltaTime);
                _currentPosition = Vector3.Lerp(_currentPosition, targetPose.Position, t);
                _currentLookAt = Vector3.Lerp(_currentLookAt, targetPose.LookAt, t);
            }

            Vector3 shakeOffset = cameraShake != null ? cameraShake.SampleOffset(deltaTime) : Vector3.zero;
            _cameraTransform.position = _currentPosition + shakeOffset;
            _cameraTransform.LookAt(_currentLookAt + shakeOffset);
        }

        private ArenaCameraPose ComputeNormalPose(MatchState state)
        {
            GetFovAndAspect(out float fov, out float aspect);
            return ArenaCameraMath.ComputePose(
                state.P1.X * UnitsToMeters,
                state.P1.Y * UnitsToMeters,
                state.P2.X * UnitsToMeters,
                state.P2.Y * UnitsToMeters,
                ArenaCameraMath.StageVisualHalfWidth,
                fov,
                aspect);
        }

        private ArenaCameraPose ComputeSuperPose(MatchState state)
        {
            GetFovAndAspect(out float fov, out float aspect);
            FighterState caster = state.SuperFreezeCaster == 1 ? state.P1 : state.P2;
            FighterState opponent = state.SuperFreezeCaster == 1 ? state.P2 : state.P1;

            return ArenaCameraMath.ComputeSuperPose(
                caster.X * UnitsToMeters,
                caster.Y * UnitsToMeters,
                opponent.X * UnitsToMeters,
                opponent.Y * UnitsToMeters,
                ArenaCameraMath.StageVisualHalfWidth,
                fov,
                aspect);
        }

        private void GetFovAndAspect(out float fov, out float aspect)
        {
            fov = _mainCamera != null ? _mainCamera.fieldOfView : ArenaCameraMath.DefaultFovDeg;
            aspect = _mainCamera != null && _mainCamera.aspect > 0.1f
                ? _mainCamera.aspect
                : ArenaCameraMath.DefaultAspect;
        }
    }
}
