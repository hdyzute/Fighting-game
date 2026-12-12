using UnityEngine;
using UnityEngine.Rendering;

namespace GamePK.Runtime
{
    public sealed class SwordTrail : MonoBehaviour
    {
        private const int MaxSamples = 32;
        private const float MaxAlpha = 0.9f;

        [SerializeField] private Material trailMaterial;
        [SerializeField] private Color trailColor = new Color(0.25f, 0.70f, 1f, 1f);

        private Mesh _mesh;
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Material _runtimeMaterial;

        private readonly Vector3[] _tipSamples = new Vector3[MaxSamples];
        private readonly Vector3[] _baseSamples = new Vector3[MaxSamples];
        private int _sampleCount;

        private readonly Vector3[] _vertices = new Vector3[MaxSamples * 2];
        private readonly Color[] _colors = new Color[MaxSamples * 2];
        private readonly Vector2[] _uvs = new Vector2[MaxSamples * 2];
        private readonly int[] _triangles = new int[(MaxSamples - 1) * 6];
        private bool _buffersInitialized;

        public void Configure(Color color, Material sharedMaterial)
        {
            trailColor = color;
            if (sharedMaterial != null)
            {
                trailMaterial = sharedMaterial;
            }

            EnsureMeshReady();
        }

        private void Awake()
        {
            EnsureMeshReady();
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_runtimeMaterial != null) Destroy(_runtimeMaterial);
        }

        public void Clear()
        {
            _sampleCount = 0;
            if (_meshRenderer != null)
            {
                _meshRenderer.enabled = false;
            }
        }

        public void PushSample(Vector3 tipWorld, Vector3 baseWorld)
        {
            EnsureMeshReady();

            if (_sampleCount < MaxSamples)
            {
                _tipSamples[_sampleCount] = tipWorld;
                _baseSamples[_sampleCount] = baseWorld;
                _sampleCount++;
            }
            else
            {
                for (int i = 1; i < MaxSamples; i++)
                {
                    _tipSamples[i - 1] = _tipSamples[i];
                    _baseSamples[i - 1] = _baseSamples[i];
                }

                _tipSamples[MaxSamples - 1] = tipWorld;
                _baseSamples[MaxSamples - 1] = baseWorld;
            }
        }

        public void Rebuild(float fadeMultiplier)
        {
            EnsureMeshReady();

            if (_sampleCount < 2)
            {
                _meshRenderer.enabled = false;
                return;
            }

            RebuildMesh(Mathf.Clamp01(fadeMultiplier));
        }

        private void RebuildMesh(float fadeMultiplier)
        {
            int count = _sampleCount;

            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? (float)i / (count - 1) : 1f;
                float alpha = t * MaxAlpha * fadeMultiplier;

                _vertices[i * 2] = _baseSamples[i];
                _vertices[i * 2 + 1] = _tipSamples[i];

                _uvs[i * 2] = new Vector2(t, 0f);
                _uvs[i * 2 + 1] = new Vector2(t, 1f);

                // Đuôi mờ dần từ 0 đến 0.9 ở mũi.
                Color baseCol = new Color(trailColor.r, trailColor.g, trailColor.b, alpha * 0.7f);
                Color tipCol = new Color(
                    Mathf.Lerp(trailColor.r, 1f, 0.35f),
                    Mathf.Lerp(trailColor.g, 1f, 0.35f),
                    Mathf.Lerp(trailColor.b, 1f, 0.35f),
                    alpha);

                _colors[i * 2] = baseCol;
                _colors[i * 2 + 1] = tipCol;
            }

            int maxVerts = MaxSamples * 2;
            int maxTriCount = (MaxSamples - 1) * 6;
            Vector3 lastBase = _baseSamples[count - 1];
            Vector3 lastTip = _tipSamples[count - 1];
            for (int i = count; i < MaxSamples; i++)
            {
                _vertices[i * 2] = lastBase;
                _vertices[i * 2 + 1] = lastTip;
                _colors[i * 2] = Color.clear;
                _colors[i * 2 + 1] = Color.clear;
                _uvs[i * 2] = new Vector2(1f, 0f);
                _uvs[i * 2 + 1] = new Vector2(1f, 1f);
            }

            if (!_buffersInitialized)
            {
                int triIdx = 0;
                for (int i = 0; i < MaxSamples - 1; i++)
                {
                    int v = i * 2;
                    _triangles[triIdx++] = v;
                    _triangles[triIdx++] = v + 1;
                    _triangles[triIdx++] = v + 2;

                    _triangles[triIdx++] = v + 2;
                    _triangles[triIdx++] = v + 1;
                    _triangles[triIdx++] = v + 3;
                }

                _mesh.SetVertices(_vertices, 0, maxVerts);
                _mesh.SetColors(_colors, 0, maxVerts);
                _mesh.SetUVs(0, _uvs, 0, maxVerts);
                _mesh.SetTriangles(_triangles, 0, maxTriCount, 0, false);
                _mesh.bounds = new Bounds(Vector3.zero, new Vector3(30f, 16f, 10f));
                _buffersInitialized = true;
            }
            else
            {
                // Cập nhật tại chỗ trên buffer kích thước cố định, tránh gọi Mesh.Clear() cấp phát lại mỗi khung.
                _mesh.SetVertices(_vertices, 0, maxVerts);
                _mesh.SetColors(_colors, 0, maxVerts);
                _mesh.SetUVs(0, _uvs, 0, maxVerts);
            }

            _meshRenderer.enabled = true;
        }

        private void EnsureMeshReady()
        {
            if (_mesh != null)
            {
                return;
            }

            _mesh = new Mesh { name = "SwordTrailMesh" };
            _mesh.MarkDynamic();

            _meshFilter = GetComponent<MeshFilter>();
            if (_meshFilter == null) _meshFilter = gameObject.AddComponent<MeshFilter>();
            _meshFilter.sharedMesh = _mesh;

            _meshRenderer = GetComponent<MeshRenderer>();
            if (_meshRenderer == null) _meshRenderer = gameObject.AddComponent<MeshRenderer>();

            if (trailMaterial != null)
            {
                _meshRenderer.sharedMaterial = trailMaterial;
            }
            else
            {
                Shader shader = Shader.Find("Sprites/Default");
                _runtimeMaterial = new Material(shader);
                _meshRenderer.sharedMaterial = _runtimeMaterial;
            }

            _meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _meshRenderer.receiveShadows = false;
            _meshRenderer.enabled = false;
        }
    }
}
