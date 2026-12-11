using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    internal sealed class CombatVisualOverlay
    {
        private const float UnitsToMeters = 1f / MatchState.UnitsPerMeter;

        private readonly GameObject _root;

        // Tay đánh cho 2 đấu sĩ
        private readonly GameObject _p1Arm;
        private readonly GameObject _p2Arm;
        private readonly MeshRenderer _p1ArmRenderer;
        private readonly MeshRenderer _p2ArmRenderer;
        private readonly Material _startupMat;
        private readonly Material _activeMat;
        private readonly Material _recoveryMat;

        // Khung F1 (Quad trong Game view, không dùng Gizmos)
        private readonly GameObject _p1HitboxQuad;
        private readonly GameObject _p2HitboxQuad;
        private readonly GameObject _p1HurtboxQuad;
        private readonly GameObject _p2HurtboxQuad;
        private readonly GameObject _p1PushboxQuad;
        private readonly GameObject _p2PushboxQuad;

        private readonly Material _hitboxMat;
        private readonly Material _hurtboxMat;
        private readonly Material _pushboxMat;
        private readonly Material _hitFlashMat;

        public Material HitFlashMaterial => _hitFlashMat;

        public CombatVisualOverlay()
        {
            _root = new GameObject("CombatVisualOverlay");

            _startupMat = CreateLitMaterial(new Color(0.72f, 0.72f, 0.72f, 1f));
            _activeMat = CreateLitMaterial(new Color(0.95f, 0.16f, 0.16f, 1f));
            _recoveryMat = CreateLitMaterial(new Color(0.32f, 0.32f, 0.35f, 1f));
            _hitFlashMat = CreateLitMaterial(Color.white);

            _hitboxMat = CreateTransparentUnlitMaterial(new Color(1f, 0.12f, 0.12f, 0.45f));
            _hurtboxMat = CreateTransparentUnlitMaterial(new Color(0.12f, 0.92f, 0.25f, 0.30f));
            _pushboxMat = CreateTransparentUnlitMaterial(new Color(1f, 0.92f, 0.12f, 0.30f));

            _p1Arm = CreateBoxPrimitive("P1_AttackArm", _startupMat, out _p1ArmRenderer);
            _p2Arm = CreateBoxPrimitive("P2_AttackArm", _startupMat, out _p2ArmRenderer);

            _p1HitboxQuad = CreateQuad("P1_Hitbox", _hitboxMat);
            _p2HitboxQuad = CreateQuad("P2_Hitbox", _hitboxMat);
            _p1HurtboxQuad = CreateQuad("P1_Hurtbox", _hurtboxMat);
            _p2HurtboxQuad = CreateQuad("P2_Hurtbox", _hurtboxMat);
            _p1PushboxQuad = CreateQuad("P1_Pushbox", _pushboxMat);
            _p2PushboxQuad = CreateQuad("P2_Pushbox", _pushboxMat);
        }

        public void UpdateOverlay(MatchState state, bool showDebugBoxes)
        {
            UpdateAttackArm(_p1Arm, _p1ArmRenderer, state.P1);
            UpdateAttackArm(_p2Arm, _p2ArmRenderer, state.P2);

            if (!showDebugBoxes)
            {
                _p1HitboxQuad.SetActive(false);
                _p2HitboxQuad.SetActive(false);
                _p1HurtboxQuad.SetActive(false);
                _p2HurtboxQuad.SetActive(false);
                _p1PushboxQuad.SetActive(false);
                _p2PushboxQuad.SetActive(false);
                return;
            }

            UpdateDebugQuad(_p1HurtboxQuad, HitResolver.GetHurtbox(state.P1), -0.55f);
            UpdateDebugQuad(_p2HurtboxQuad, HitResolver.GetHurtbox(state.P2), -0.55f);

            UpdateDebugQuad(_p1PushboxQuad, HitResolver.GetPushbox(state.P1), -0.50f);
            UpdateDebugQuad(_p2PushboxQuad, HitResolver.GetPushbox(state.P2), -0.50f);

            UpdateOptionalDebugQuad(_p1HitboxQuad, HitResolver.GetActiveHitbox(state.P1), -0.60f);
            UpdateOptionalDebugQuad(_p2HitboxQuad, HitResolver.GetActiveHitbox(state.P2), -0.60f);
        }

        public void Dispose()
        {
            DestroyObject(_root);
            DestroyObject(_startupMat);
            DestroyObject(_activeMat);
            DestroyObject(_recoveryMat);
            DestroyObject(_hitFlashMat);
            DestroyObject(_hitboxMat);
            DestroyObject(_hurtboxMat);
            DestroyObject(_pushboxMat);
        }

        private void UpdateAttackArm(GameObject arm, MeshRenderer renderer, FighterState fighter)
        {
            Box? box = HitResolver.GetAttackHitboxWorld(fighter);
            if (!box.HasValue)
            {
                arm.SetActive(false);
                return;
            }

            AttackPhase phase = AttackSystem.GetPhase(fighter);
            if (phase == AttackPhase.Active)
            {
                renderer.sharedMaterial = _activeMat;
            }
            else if (phase == AttackPhase.Recovery)
            {
                renderer.sharedMaterial = _recoveryMat;
            }
            else
            {
                renderer.sharedMaterial = _startupMat;
            }

            Box b = box.Value;
            arm.transform.position = new Vector3(
                b.X * UnitsToMeters,
                (b.Bottom + b.Height * 0.5f) * UnitsToMeters,
                0f);
            arm.transform.localScale = new Vector3(
                b.Width * UnitsToMeters,
                b.Height * UnitsToMeters,
                0.24f);
            arm.SetActive(true);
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

        private GameObject CreateBoxPrimitive(string name, Material mat, out MeshRenderer renderer)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(_root.transform, false);
            RemoveCollider(go);

            renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && mat != null)
            {
                renderer.sharedMaterial = mat;
            }

            go.SetActive(false);
            return go;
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
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            go.SetActive(false);
            return go;
        }

        private static Material CreateLitMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }

            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            return mat;
        }

        private static Material CreateTransparentUnlitMaterial(Color color)
        {
            // Sprites/Default là shader Unlit hỗ trợ alpha luôn nằm trong AlwaysIncludedShaders.
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }

            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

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
