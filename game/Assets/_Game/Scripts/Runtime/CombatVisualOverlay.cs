using GamePK.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace GamePK.Runtime
{
    internal sealed class CombatVisualOverlay
    {
        private const float UnitsToMeters = 1f / MatchState.UnitsPerMeter;

        private readonly GameObject _root;

        // Khung F1 (Quad trong Game view, không dùng Gizmos)
        private readonly GameObject _p1HitboxQuad;
        private readonly GameObject _p2HitboxQuad;
        private readonly GameObject _p1HurtboxQuad;
        private readonly GameObject _p2HurtboxQuad;
        private readonly GameObject _p1PushboxQuad;
        private readonly GameObject _p2PushboxQuad;
        private readonly GameObject _p1ThrowRangeRing;
        private readonly GameObject _p2ThrowRangeRing;
        private readonly GameObject _p1ProjectileQuad;
        private readonly GameObject _p2ProjectileQuad;

        private readonly Material _hitboxMat;
        private readonly Material _hurtboxMat;
        private readonly Material _pushboxMat;
        private readonly Material _throwRangeMat;
        private readonly Mesh _throwRangeMesh;

        public CombatVisualOverlay()
        {
            _root = new GameObject("CombatVisualOverlay");

            _hitboxMat = CreateTransparentUnlitMaterial(new Color(1f, 0.12f, 0.12f, 0.45f));
            _hurtboxMat = CreateTransparentUnlitMaterial(new Color(0.12f, 0.92f, 0.25f, 0.30f));
            _pushboxMat = CreateTransparentUnlitMaterial(new Color(1f, 0.92f, 0.12f, 0.30f));
            _throwRangeMat = CreateTransparentUnlitMaterial(new Color(0.88f, 0.25f, 1.0f, 0.70f));
            _throwRangeMesh = CreateRingMesh(CombatConfig.ThrowRange * UnitsToMeters, 0.055f, 36);

            _p1HitboxQuad = CreateQuad("P1_Hitbox", _hitboxMat);
            _p2HitboxQuad = CreateQuad("P2_Hitbox", _hitboxMat);
            _p1HurtboxQuad = CreateQuad("P1_Hurtbox", _hurtboxMat);
            _p2HurtboxQuad = CreateQuad("P2_Hurtbox", _hurtboxMat);
            _p1PushboxQuad = CreateQuad("P1_Pushbox", _pushboxMat);
            _p2PushboxQuad = CreateQuad("P2_Pushbox", _pushboxMat);
            _p1ThrowRangeRing = CreateRingObject("P1_ThrowRange", _throwRangeMesh, _throwRangeMat);
            _p2ThrowRangeRing = CreateRingObject("P2_ThrowRange", _throwRangeMesh, _throwRangeMat);
            _p1ProjectileQuad = CreateQuad("P1_ProjectileHitbox", _hitboxMat);
            _p2ProjectileQuad = CreateQuad("P2_ProjectileHitbox", _hitboxMat);
        }

        private bool _warmingUp;

        public void Warmup()
        {
            _warmingUp = true;
            Vector3 tinyPos = new Vector3(0f, 1.2f, 2.0f);
            Vector3 tinyScale = Vector3.one * 0.002f;
            _p1HitboxQuad.transform.position = tinyPos;
            _p1HitboxQuad.transform.localScale = tinyScale;
            _p1HitboxQuad.SetActive(true);
            _p1HurtboxQuad.transform.position = tinyPos;
            _p1HurtboxQuad.transform.localScale = tinyScale;
            _p1HurtboxQuad.SetActive(true);
            _p1PushboxQuad.transform.position = tinyPos;
            _p1PushboxQuad.transform.localScale = tinyScale;
            _p1PushboxQuad.SetActive(true);
            _p1ThrowRangeRing.transform.position = tinyPos;
            _p1ThrowRangeRing.transform.localScale = tinyScale;
            _p1ThrowRangeRing.SetActive(true);
        }

        public void UpdateOverlay(MatchState state, bool showDebugBoxes)
        {
            if (_warmingUp)
            {
                _warmingUp = false;
                _p1ThrowRangeRing.transform.localScale = Vector3.one;
                if (!showDebugBoxes)
                {
                    return;
                }
            }

            if (!showDebugBoxes)
            {
                _p1HitboxQuad.SetActive(false);
                _p2HitboxQuad.SetActive(false);
                _p1HurtboxQuad.SetActive(false);
                _p2HurtboxQuad.SetActive(false);
                _p1PushboxQuad.SetActive(false);
                _p2PushboxQuad.SetActive(false);
                _p1ThrowRangeRing.SetActive(false);
                _p2ThrowRangeRing.SetActive(false);
                _p1ProjectileQuad.SetActive(false);
                _p2ProjectileQuad.SetActive(false);
                return;
            }

            UpdateOptionalDebugQuad(_p1HurtboxQuad, HitResolver.GetHurtbox(state.P1), -0.55f);
            UpdateOptionalDebugQuad(_p2HurtboxQuad, HitResolver.GetHurtbox(state.P2), -0.55f);

            UpdateDebugQuad(_p1PushboxQuad, HitResolver.GetPushbox(state.P1), -0.50f);
            UpdateDebugQuad(_p2PushboxQuad, HitResolver.GetPushbox(state.P2), -0.50f);

            UpdateOptionalDebugQuad(_p1HitboxQuad, HitResolver.GetActiveHitbox(state.P1), -0.60f);
            UpdateOptionalDebugQuad(_p2HitboxQuad, HitResolver.GetActiveHitbox(state.P2), -0.60f);

            UpdateOptionalDebugQuad(_p1ProjectileQuad, state.P1Projectile.Active ? state.P1Projectile.GetHitbox() : (Box?)null, -0.61f);
            UpdateOptionalDebugQuad(_p2ProjectileQuad, state.P2Projectile.Active ? state.P2Projectile.GetHitbox() : (Box?)null, -0.61f);

            UpdateThrowRangeRing(_p1ThrowRangeRing, state.P1);
            UpdateThrowRangeRing(_p2ThrowRangeRing, state.P2);
        }

        public void Dispose()
        {
            DestroyObject(_root);
            DestroyObject(_hitboxMat);
            DestroyObject(_hurtboxMat);
            DestroyObject(_pushboxMat);
            DestroyObject(_throwRangeMat);
            DestroyObject(_throwRangeMesh);
        }

        private static void UpdateThrowRangeRing(GameObject ring, FighterState fighter)
        {
            bool show = fighter.Action == FighterAction.ThrowAttempt;
            ring.SetActive(show);
            if (show)
            {
                ring.transform.position = new Vector3(
                    fighter.X * UnitsToMeters,
                    fighter.Y * UnitsToMeters + 0.90f,
                    -0.62f);
            }
        }

        private GameObject CreateRingObject(string name, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            return go;
        }

        private static Mesh CreateRingMesh(float outerRadius, float thickness, int segments)
        {
            float innerRadius = Mathf.Max(0.01f, outerRadius - thickness);
            Vector3[] verts = new Vector3[segments * 2];
            int[] tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                verts[i * 2] = new Vector3(cos * innerRadius, sin * innerRadius, 0f);
                verts[i * 2 + 1] = new Vector3(cos * outerRadius, sin * outerRadius, 0f);

                int next = (i + 1) % segments;
                int t = i * 6;
                tris[t] = i * 2;
                tris[t + 1] = i * 2 + 1;
                tris[t + 2] = next * 2 + 1;
                tris[t + 3] = i * 2;
                tris[t + 4] = next * 2 + 1;
                tris[t + 5] = next * 2;
            }

            Mesh mesh = new Mesh { name = "ThrowRangeRing" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void UpdateOptionalDebugQuad(GameObject quad, Box? box, float z)
        {
            if (!box.HasValue)
            {
                quad.SetActive(false);
                return;
            }

            UpdateDebugQuad(quad, box.Value, z);
        }

        private static void UpdateDebugQuad(GameObject quad, Box box, float z)
        {
            quad.transform.position = new Vector3(
                box.X * UnitsToMeters,
                (box.Bottom + box.Height * 0.5f) * UnitsToMeters,
                z);
            quad.transform.localScale = new Vector3(
                box.Width * UnitsToMeters,
                box.Height * UnitsToMeters,
                1f);
            quad.SetActive(true);
        }

        private GameObject CreateQuad(string name, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(_root.transform, false);
            RemoveCollider(go);

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && mat != null)
            {
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            go.SetActive(false);
            return go;
        }

        private static Material CreateTransparentUnlitMaterial(Color color)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Object.Destroy(collider);
            }
        }

        private static void DestroyObject(Object obj)
        {
            if (obj != null)
            {
                Object.Destroy(obj);
            }
        }
    }
}
