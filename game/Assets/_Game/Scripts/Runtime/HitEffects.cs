using GamePK.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace GamePK.Runtime
{
    public sealed class HitEffects : MonoBehaviour
    {
        private const int SparkPoolSize = 120;
        private const int RingPoolSize = 12;
        private const int DustPoolSize = 48;

        private struct SparkItem
        {
            public GameObject Go;
            public MeshRenderer Renderer;
            public MaterialPropertyBlock PropBlock;
            public Vector3 Velocity;
            public Color StartColor;
            public Color EndColor;
            public float Age;
            public float Lifetime;
            public float BaseLength;
            public float BaseThickness;
            public bool Active;
        }

        private struct RingItem
        {
            public GameObject Go;
            public MeshRenderer Renderer;
            public MaterialPropertyBlock PropBlock;
            public float Age;
            public float Duration;
            public float MaxDiameter;
            public bool Active;
        }

        private struct DustItem
        {
            public GameObject Go;
            public MeshRenderer Renderer;
            public MaterialPropertyBlock PropBlock;
            public Vector3 Velocity;
            public float Age;
            public float Lifetime;
            public float StartScale;
            public float EndScale;
            public bool Active;
        }

        [SerializeField] private Material sparkAdditiveMaterial;
        [SerializeField] private Material flashRingMaterial;
        [SerializeField] private Material dustMaterial;

        private Transform _poolRoot;
        private SparkItem[] _sparks;
        private RingItem[] _rings;
        private DustItem[] _dusts;
        private int _sparkCursor;
        private int _ringCursor;
        private int _dustCursor;

        private Texture2D _ringTexture;
        private Texture2D _softCircleTexture;
        private Material _runtimeSparkMat;
        private Material _runtimeRingMat;
        private Material _runtimeDustMat;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            EnsurePoolsCreated();
        }

        private void OnDestroy()
        {
            if (_poolRoot != null)
            {
                Destroy(_poolRoot.gameObject);
            }

            if (_ringTexture != null) Destroy(_ringTexture);
            if (_softCircleTexture != null) Destroy(_softCircleTexture);
            if (_runtimeSparkMat != null) Destroy(_runtimeSparkMat);
            if (_runtimeRingMat != null) Destroy(_runtimeRingMat);
            if (_runtimeDustMat != null) Destroy(_runtimeDustMat);
        }

        public void TickVisuals(float deltaTime)
        {
            if (_sparks == null)
            {
                return;
            }

            UpdateSparks(deltaTime);
            UpdateRings(deltaTime);
            UpdateDusts(deltaTime);
        }

        public void ResetAll()
        {
            if (_sparks == null)
            {
                return;
            }

            for (int i = 0; i < _sparks.Length; i++)
            {
                _sparks[i].Active = false;
                _sparks[i].Go.SetActive(false);
            }

            for (int i = 0; i < _rings.Length; i++)
            {
                _rings[i].Active = false;
                _rings[i].Go.SetActive(false);
            }

            for (int i = 0; i < _dusts.Length; i++)
            {
                _dusts[i].Active = false;
                _dusts[i].Go.SetActive(false);
            }
        }

        public void SpawnHit(Vector3 worldPos, int attackDirX, AttackStrength strength, bool isKo, FeelSettings settings)
        {
            EnsurePoolsCreated();

            StrengthFeelProfile profile = settings.GetProfile(strength, isKo);
            Vector3 hitPos = new Vector3(worldPos.x, worldPos.y, -0.35f);

            // 1. Tia lửa hình nón 60° theo hướng đòn
            float baseAngleDeg = attackDirX >= 0 ? 12f : 168f;
            float halfCone = settings.SparkConeDegrees * 0.5f;
            int count = Mathf.Clamp(profile.SparkCount, 1, SparkPoolSize);

            for (int i = 0; i < count; i++)
            {
                float angleDeg = baseAngleDeg + Random.Range(-halfCone, halfCone);
                float angleRad = angleDeg * Mathf.Deg2Rad;
                float speed = Random.Range(settings.SparkMinSpeed, settings.SparkMaxSpeed);
                if (isKo)
                {
                    speed *= 1.35f;
                }

                Vector3 vel = new Vector3(Mathf.Cos(angleRad) * speed, Mathf.Sin(angleRad) * speed, Random.Range(-0.8f, 0.8f));
                float life = Random.Range(settings.SparkMinLife, settings.SparkMaxLife);
                float length = isKo ? Random.Range(0.28f, 0.50f) : Random.Range(0.18f, 0.34f);

                SpawnSpark(
                    hitPos,
                    vel,
                    life,
                    length,
                    0.055f,
                    new Color(1f, 0.98f, 0.82f, 1f),
                    new Color(1f, 0.62f, 0.15f, 0f));
            }

            // 2. Vòng sáng loé ra ở điểm trúng
            SpawnFlashRing(hitPos, profile.FlashRingDiameter, settings.FlashRingDuration);
        }

        public void SpawnThrowTech(Vector3 worldPos, FeelSettings settings)
        {
            EnsurePoolsCreated();
            Vector3 midPos = new Vector3(worldPos.x, worldPos.y, -0.35f);
            SpawnFlashRing(midPos, 1.45f, Mathf.Max(0.14f, settings.FlashRingDuration));

            for (int i = 0; i < 12; i++)
            {
                float angleRad = (i * 30f + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
                float speed = Random.Range(settings.SparkMinSpeed, settings.SparkMaxSpeed) * 0.85f;
                Vector3 vel = new Vector3(Mathf.Cos(angleRad) * speed, Mathf.Sin(angleRad) * speed, 0f);
                SpawnSpark(
                    midPos,
                    vel,
                    Random.Range(0.14f, 0.24f),
                    Random.Range(0.16f, 0.28f),
                    0.045f,
                    Color.white,
                    new Color(0.85f, 0.95f, 1f, 0f));
            }
        }

        public void SpawnBlock(Vector3 worldPos, int attackDirX, AttackStrength strength, FeelSettings settings)
        {
            EnsurePoolsCreated();

            StrengthFeelProfile profile = settings.GetProfile(strength, false);
            float ratio = settings.BlockSparkRatio > 0f ? settings.BlockSparkRatio : 0.6f;
            Vector3 hitPos = new Vector3(worldPos.x, worldPos.y, -0.35f);

            float baseAngleDeg = attackDirX >= 0 ? 15f : 165f;
            float halfCone = settings.SparkConeDegrees * 0.5f;
            int count = Mathf.Clamp(Mathf.Max(3, Mathf.RoundToInt(profile.SparkCount * ratio)), 1, SparkPoolSize);

            for (int i = 0; i < count; i++)
            {
                float angleDeg = baseAngleDeg + Random.Range(-halfCone, halfCone);
                float angleRad = angleDeg * Mathf.Deg2Rad;
                float speed = Random.Range(settings.SparkMinSpeed, settings.SparkMaxSpeed) * 0.78f;
                Vector3 vel = new Vector3(Mathf.Cos(angleRad) * speed, Mathf.Sin(angleRad) * speed, Random.Range(-0.5f, 0.5f));
                float life = Random.Range(settings.SparkMinLife, settings.SparkMaxLife) * 0.75f;
                float length = Random.Range(0.18f, 0.34f) * ratio;

                SpawnSpark(
                    hitPos,
                    vel,
                    life,
                    length,
                    0.055f * ratio,
                    new Color(0.80f, 0.96f, 1f, 1f),
                    new Color(0.20f, 0.62f, 1f, 0f));
            }
        }

        public void SpawnDust(Vector3 footWorldPos, bool isBigKoLanding)
        {
            EnsurePoolsCreated();

            int count = isBigKoLanding ? 14 : 5;
            Vector3 origin = new Vector3(footWorldPos.x, Mathf.Max(0.05f, footWorldPos.y + 0.05f), -0.15f);

            for (int i = 0; i < count; i++)
            {
                float side = (i % 2 == 0 ? 1f : -1f) * Random.Range(0.6f, 1.4f);
                float speedX = side * (isBigKoLanding ? Random.Range(2.0f, 4.5f) : Random.Range(0.9f, 2.2f));
                float speedY = isBigKoLanding ? Random.Range(1.2f, 2.8f) : Random.Range(0.4f, 1.2f);
                float life = isBigKoLanding ? Random.Range(0.32f, 0.55f) : Random.Range(0.20f, 0.35f);
                float startScale = isBigKoLanding ? Random.Range(0.22f, 0.36f) : Random.Range(0.12f, 0.20f);
                float endScale = startScale * (isBigKoLanding ? 2.4f : 1.9f);

                SpawnDustPuff(origin + new Vector3(Random.Range(-0.15f, 0.15f), 0f, 0f), new Vector3(speedX, speedY, 0f), life, startScale, endScale);
            }
        }

        private void SpawnSpark(
            Vector3 position,
            Vector3 velocity,
            float lifetime,
            float baseLength,
            float baseThickness,
            Color startColor,
            Color endColor)
        {
            int idx = _sparkCursor;
            _sparkCursor = (_sparkCursor + 1) % _sparks.Length;

            ref SparkItem item = ref _sparks[idx];
            item.Active = true;
            item.Age = 0f;
            item.Lifetime = lifetime;
            item.Velocity = velocity;
            item.BaseLength = baseLength;
            item.BaseThickness = baseThickness;
            item.StartColor = startColor;
            item.EndColor = endColor;

            item.Go.transform.position = position;
            OrientSpark(item.Go.transform, velocity, baseLength, baseThickness, 1f);
            ApplyColor(item.Renderer, item.PropBlock, startColor);
            item.Go.SetActive(true);
        }

        private void SpawnFlashRing(Vector3 position, float maxDiameter, float duration)
        {
            int idx = _ringCursor;
            _ringCursor = (_ringCursor + 1) % _rings.Length;

            ref RingItem item = ref _rings[idx];
            item.Active = true;
            item.Age = 0f;
            item.Duration = Mathf.Max(0.02f, duration);
            item.MaxDiameter = maxDiameter;

            item.Go.transform.position = position;
            item.Go.transform.localScale = Vector3.zero;
            ApplyColor(item.Renderer, item.PropBlock, new Color(1f, 0.97f, 0.80f, 1f));
            item.Go.SetActive(true);
        }

        private void SpawnDustPuff(Vector3 position, Vector3 velocity, float lifetime, float startScale, float endScale)
        {
            int idx = _dustCursor;
            _dustCursor = (_dustCursor + 1) % _dusts.Length;

            ref DustItem item = ref _dusts[idx];
            item.Active = true;
            item.Age = 0f;
            item.Lifetime = lifetime;
            item.Velocity = velocity;
            item.StartScale = startScale;
            item.EndScale = endScale;

            item.Go.transform.position = position;
            item.Go.transform.localScale = new Vector3(startScale, startScale, 1f);
            ApplyColor(item.Renderer, item.PropBlock, new Color(0.82f, 0.80f, 0.76f, 0.65f));
            item.Go.SetActive(true);
        }

        private void UpdateSparks(float dt)
        {
            for (int i = 0; i < _sparks.Length; i++)
            {
                ref SparkItem item = ref _sparks[i];
                if (!item.Active)
                {
                    continue;
                }

                item.Age += dt;
                if (item.Age >= item.Lifetime)
                {
                    item.Active = false;
                    item.Go.SetActive(false);
                    continue;
                }

                float t = item.Age / item.Lifetime;
                item.Velocity.y -= 10f * dt;
                item.Velocity *= Mathf.Max(0f, 1f - 3.5f * dt);
                item.Go.transform.position += item.Velocity * dt;

                OrientSpark(item.Go.transform, item.Velocity, item.BaseLength, item.BaseThickness, 1f - t * 0.65f);
                Color c = Color.Lerp(item.StartColor, item.EndColor, t);
                ApplyColor(item.Renderer, item.PropBlock, c);
            }
        }

        private void UpdateRings(float dt)
        {
            for (int i = 0; i < _rings.Length; i++)
            {
                ref RingItem item = ref _rings[i];
                if (!item.Active)
                {
                    continue;
                }

                item.Age += dt;
                if (item.Age >= item.Duration)
                {
                    item.Active = false;
                    item.Go.SetActive(false);
                    continue;
                }

                float t = item.Age / item.Duration;
                float eased = 1f - (1f - t) * (1f - t);
                float diameter = item.MaxDiameter * eased;
                item.Go.transform.localScale = new Vector3(diameter, diameter, 1f);

                float alpha = 1f - t;
                ApplyColor(item.Renderer, item.PropBlock, new Color(1f, 0.95f, 0.75f, alpha));
            }
        }

        private void UpdateDusts(float dt)
        {
            for (int i = 0; i < _dusts.Length; i++)
            {
                ref DustItem item = ref _dusts[i];
                if (!item.Active)
                {
                    continue;
                }

                item.Age += dt;
                if (item.Age >= item.Lifetime)
                {
                    item.Active = false;
                    item.Go.SetActive(false);
                    continue;
                }

                float t = item.Age / item.Lifetime;
                item.Velocity *= Mathf.Max(0f, 1f - 5f * dt);
                item.Go.transform.position += item.Velocity * dt;

                float scale = Mathf.Lerp(item.StartScale, item.EndScale, t);
                item.Go.transform.localScale = new Vector3(scale, scale, 1f);
                ApplyColor(item.Renderer, item.PropBlock, new Color(0.82f, 0.80f, 0.76f, (1f - t) * 0.6f));
            }
        }

        private void EnsurePoolsCreated()
        {
            if (_sparks != null)
            {
                return;
            }

            GameObject rootGo = new GameObject("HitEffectsPool");
            _poolRoot = rootGo.transform;

            _ringTexture = GenerateRingTexture(64);
            _softCircleTexture = GenerateSoftCircleTexture(32);

            Material sparkMat = ResolveSparkMaterial();
            Material ringMat = ResolveRingMaterial();
            Material dustMat = ResolveDustMaterial();

            _sparks = new SparkItem[SparkPoolSize];
            for (int i = 0; i < SparkPoolSize; i++)
            {
                GameObject go = CreateQuad($"Spark_{i}", sparkMat, out MeshRenderer renderer);
                _sparks[i] = new SparkItem
                {
                    Go = go,
                    Renderer = renderer,
                    PropBlock = new MaterialPropertyBlock(),
                    Active = false
                };
            }

            _rings = new RingItem[RingPoolSize];
            for (int i = 0; i < RingPoolSize; i++)
            {
                GameObject go = CreateQuad($"FlashRing_{i}", ringMat, out MeshRenderer renderer);
                _rings[i] = new RingItem
                {
                    Go = go,
                    Renderer = renderer,
                    PropBlock = new MaterialPropertyBlock(),
                    Active = false
                };
            }

            _dusts = new DustItem[DustPoolSize];
            for (int i = 0; i < DustPoolSize; i++)
            {
                GameObject go = CreateQuad($"Dust_{i}", dustMat, out MeshRenderer renderer);
                _dusts[i] = new DustItem
                {
                    Go = go,
                    Renderer = renderer,
                    PropBlock = new MaterialPropertyBlock(),
                    Active = false
                };
            }
        }

        private Material ResolveSparkMaterial()
        {
            if (sparkAdditiveMaterial != null)
            {
                return sparkAdditiveMaterial;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            _runtimeSparkMat = new Material(shader);
            ConfigureAdditive(_runtimeSparkMat);
            return _runtimeSparkMat;
        }

        private Material ResolveRingMaterial()
        {
            if (flashRingMaterial != null)
            {
                _runtimeRingMat = new Material(flashRingMaterial);
                _runtimeRingMat.mainTexture = _ringTexture;
                return _runtimeRingMat;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            _runtimeRingMat = new Material(shader);
            ConfigureAdditive(_runtimeRingMat);
            _runtimeRingMat.mainTexture = _ringTexture;
            return _runtimeRingMat;
        }

        private Material ResolveDustMaterial()
        {
            if (dustMaterial != null)
            {
                _runtimeDustMat = new Material(dustMaterial);
                _runtimeDustMat.mainTexture = _softCircleTexture;
                return _runtimeDustMat;
            }

            Shader shader = Shader.Find("Sprites/Default");
            _runtimeDustMat = new Material(shader);
            _runtimeDustMat.mainTexture = _softCircleTexture;
            return _runtimeDustMat;
        }

        private static void ConfigureAdditive(Material mat)
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f); // Additive
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }

        private GameObject CreateQuad(string name, Material mat, out MeshRenderer renderer)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(_poolRoot, false);

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            go.SetActive(false);
            return go;
        }

        private static void OrientSpark(Transform tr, Vector3 velocity, float baseLength, float baseThickness, float scaleFactor)
        {
            float angleDeg = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            tr.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            tr.localScale = new Vector3(baseLength * scaleFactor, baseThickness * scaleFactor, 1f);
        }

        private static void ApplyColor(MeshRenderer renderer, MaterialPropertyBlock block, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            renderer.SetPropertyBlock(block);
        }

        private static Texture2D GenerateRingTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    // Vòng sáng nét ở bán kính ~0.78, mờ dần hai mép.
                    float distFromRing = Mathf.Abs(r - 0.78f);
                    float alpha = Mathf.Clamp01(1f - distFromRing / 0.16f);
                    alpha = alpha * alpha;
                    if (r > 1f) alpha = 0f;

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateSoftCircleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - r);
                    alpha = alpha * alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return tex;
        }
    }
}
