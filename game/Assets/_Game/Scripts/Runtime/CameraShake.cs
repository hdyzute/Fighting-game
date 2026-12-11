using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class CameraShake : MonoBehaviour
    {
        private bool _enabled = true;
        private float _amplitude;
        private float _duration;
        private float _remaining;

        public bool ShakeEnabled => _enabled;

        public void ToggleEnabled()
        {
            SetEnabled(!_enabled);
        }

        public void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            if (!_enabled)
            {
                ResetShake();
            }
        }

        public void Trigger(float amplitude, float durationSeconds)
        {
            if (!_enabled || amplitude <= 0f || durationSeconds <= 0f)
            {
                return;
            }

            if (amplitude >= _amplitude || _remaining <= 0f)
            {
                _amplitude = amplitude;
                _duration = durationSeconds;
                _remaining = durationSeconds;
            }
        }

        public void ResetShake()
        {
            _amplitude = 0f;
            _duration = 0f;
            _remaining = 0f;
        }

        public Vector3 SampleOffset(float deltaTime)
        {
            if (!_enabled || _remaining <= 0f || _duration <= 0f)
            {
                return Vector3.zero;
            }

            float ratio = Mathf.Clamp01(_remaining / _duration);
            float currentAmp = _amplitude * ratio;

            _remaining -= deltaTime;
            if (_remaining < 0f)
            {
                _remaining = 0f;
            }

            float offsetX = Random.Range(-1f, 1f) * currentAmp;
            float offsetY = Random.Range(-1f, 1f) * currentAmp;
            return new Vector3(offsetX, offsetY, 0f);
        }
    }
}
