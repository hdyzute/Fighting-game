using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class ArenaParallaxController : MonoBehaviour
    {
        [SerializeField] private Transform[] layers;
        [SerializeField] private float[] horizontalFactors;

        private float[] _baseX;
        private Camera _mainCamera;

        private void Awake()
        {
            CacheInitialPositions();
        }

        private void LateUpdate()
        {
            if (layers == null || layers.Length == 0)
            {
                return;
            }

            if (_baseX == null || _baseX.Length != layers.Length)
            {
                CacheInitialPositions();
            }

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (_mainCamera == null)
            {
                return;
            }

            float camX = _mainCamera.transform.position.x;
            for (int i = 0; i < layers.Length; i++)
            {
                Transform layer = layers[i];
                if (layer == null)
                {
                    continue;
                }

                float factor = horizontalFactors != null && i < horizontalFactors.Length
                    ? horizontalFactors[i]
                    : 0f;

                Vector3 pos = layer.localPosition;
                pos.x = _baseX[i] + camX * factor;
                layer.localPosition = pos;
            }
        }

        private void CacheInitialPositions()
        {
            if (layers == null)
            {
                return;
            }

            _baseX = new float[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                _baseX[i] = layers[i] != null ? layers[i].localPosition.x : 0f;
            }
        }
    }
}
