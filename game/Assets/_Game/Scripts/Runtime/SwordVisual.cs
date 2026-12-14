using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class SwordVisual : MonoBehaviour
    {
        public const float BladeLength = 0.92f;
        private const float TrailInnerFraction = 0.20f;
        private const float MaxTrailAngleStepDeg = 8f;
        private const int PostActiveTrailTicks = 4;

        // Khớp lòng bàn tay phải của Mixamo Humanoid (lưỡi kiếm chĩa về phía trước đối thủ).
        public static readonly Vector3 HandLocalOffset = new Vector3(0.015f, 0.085f, -0.02f);
        public static readonly Quaternion HandLocalRotation = Quaternion.Euler(-90f, 0f, 0f);

        private Transform _pivot;
        private MeshRenderer _bladeRenderer;
        private MeshRenderer _guardRenderer;
        private Material _runtimeBladeMat;
        private Material _runtimeGuardMat;
        private JianSwordVisualPart _jianPart;
        private SwordTrail _trail;
        private bool _wasTrailing;
        private int _lastAttackTick = -1;
        private float _lastTrailAngleDeg;

        public void Initialize(string label, Color trailColor, Material trailMaterial, Material bladeMaterial = null)
        {
            if (_pivot != null)
            {
                return;
            }

            GameObject pivotGo = new GameObject(label + "_SwordPivot");
            _pivot = pivotGo.transform;
            _pivot.SetParent(transform, false);

            // Chuôi và chắn kiếm gọn để thấy rõ hướng cầm kiếm trong bàn tay.
            GameObject hiltGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hiltGo.name = label + "_Hilt";
            RemoveCollider(hiltGo);
            hiltGo.transform.SetParent(_pivot, false);
            hiltGo.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            hiltGo.transform.localScale = new Vector3(0.038f, 0.20f, 0.038f);

            GameObject guardGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            guardGo.name = label + "_Guard";
            RemoveCollider(guardGo);
            guardGo.transform.SetParent(_pivot, false);
            guardGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            guardGo.transform.localScale = new Vector3(0.18f, 0.028f, 0.055f);

            GameObject bladeGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bladeGo.name = label + "_Blade";
            RemoveCollider(bladeGo);
            bladeGo.transform.SetParent(_pivot, false);
            bladeGo.transform.localPosition = new Vector3(0f, 0.04f + BladeLength * 0.5f, 0f);
            bladeGo.transform.localScale = new Vector3(0.055f, BladeLength, 0.026f);

            _bladeRenderer = bladeGo.GetComponent<MeshRenderer>();
            _guardRenderer = guardGo.GetComponent<MeshRenderer>();
            MeshRenderer hiltRenderer = hiltGo.GetComponent<MeshRenderer>();

            if (bladeMaterial != null)
            {
                if (_bladeRenderer != null) _bladeRenderer.sharedMaterial = bladeMaterial;
            }
            else
            {
                Shader bladeShader = Shader.Find("GamePK/IceSwordGlow") ?? Shader.Find("Universal Render Pipeline/Unlit");
                _runtimeBladeMat = new Material(bladeShader);
                Color iceGlow = Color.Lerp(new Color(0.65f, 0.94f, 1.0f, 1f), trailColor, 0.35f) * 1.55f;
                if (_runtimeBladeMat.HasProperty("_BaseColor")) _runtimeBladeMat.SetColor("_BaseColor", iceGlow);
                if (_runtimeBladeMat.HasProperty("_Color")) _runtimeBladeMat.SetColor("_Color", iceGlow);
                if (_bladeRenderer != null) _bladeRenderer.sharedMaterial = _runtimeBladeMat;
            }

            Shader guardShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _runtimeGuardMat = new Material(guardShader);
            Color darkMetal = new Color(0.18f, 0.22f, 0.30f, 1f);
            if (_runtimeGuardMat.HasProperty("_BaseColor")) _runtimeGuardMat.SetColor("_BaseColor", darkMetal);
            if (_runtimeGuardMat.HasProperty("_Color")) _runtimeGuardMat.SetColor("_Color", darkMetal);
            if (_guardRenderer != null) _guardRenderer.sharedMaterial = _runtimeGuardMat;
            if (hiltRenderer != null) hiltRenderer.sharedMaterial = _runtimeGuardMat;

            GameObject trailGo = new GameObject(label + "_SwordTrail");
            trailGo.transform.position = Vector3.zero;
            trailGo.transform.rotation = Quaternion.identity;
            _trail = trailGo.AddComponent<SwordTrail>();
            _trail.Configure(trailColor, trailMaterial);
        }

        public void InitializeJian(
            string label,
            Color trailColor,
            Material trailMaterial,
            Material bladeMat,
            Material guardMat,
            Material gripMat,
            Material tasselMat)
        {
            if (_pivot != null)
            {
                return;
            }

            GameObject pivotGo = new GameObject(label + "_SwordPivot");
            _pivot = pivotGo.transform;
            _pivot.SetParent(transform, false);

            _jianPart = new JianSwordVisualPart();
            _jianPart.Build(_pivot, label, bladeMat, guardMat, gripMat, tasselMat);

            GameObject trailGo = new GameObject(label + "_SwordTrail");
            trailGo.transform.position = Vector3.zero;
            trailGo.transform.rotation = Quaternion.identity;
            _trail = trailGo.AddComponent<SwordTrail>();
            _trail.Configure(trailColor, trailMaterial);
        }

        private void OnDestroy()
        {
            _jianPart?.Dispose();
            if (_runtimeBladeMat != null) Destroy(_runtimeBladeMat);
            if (_runtimeGuardMat != null) Destroy(_runtimeGuardMat);
            if (_trail != null) Destroy(_trail.gameObject);
        }

        public void WarmupTrail()
        {
            if (_trail == null) return;
            Vector3 p = new Vector3(0f, 1.2f, 2.0f);
            _trail.Clear();
            _trail.PushSample(p, p + Vector3.up * 0.002f);
            _trail.PushSample(p + Vector3.right * 0.002f, p + new Vector3(0.002f, 0.002f, 0f));
            _trail.Rebuild(0.01f);
        }

        public void ResetVisual()
        {
            _wasTrailing = false;
            _lastAttackTick = -1;
            _jianPart?.ResetTassel();
            _trail?.Clear();
        }

        public void SetHitFlash(float amount, Color color)
        {
            _jianPart?.SetHitFlash(amount, color);
        }

        public void UpdateAttachedToHand(
            Transform rightHand,
            FighterState fighter,
            FeelSettings settings,
            bool inHitstop,
            Vector3? localOffset = null,
            Quaternion? localRotation = null)
        {
            if (_pivot == null || rightHand == null)
            {
                return;
            }

            if (fighter.Action == FighterAction.Thrown)
            {
                _pivot.gameObject.SetActive(false);
                ClearTrailIfActive();
                _lastAttackTick = -1;
                return;
            }

            _pivot.gameObject.SetActive(true);
            _pivot.position = rightHand.TransformPoint(localOffset ?? HandLocalOffset);
            _pivot.rotation = rightHand.rotation * (localRotation ?? HandLocalRotation);
            _jianPart?.UpdateTassel(inHitstop, Time.unscaledDeltaTime);

            UpdateAttachedTrail(fighter, settings, inHitstop);
        }

        public void UpdateFromState(FighterState fighter, BlockStance guardStance, FeelSettings settings, bool inHitstop)
        {
            if (_pivot == null)
            {
                return;
            }

            if (fighter.Action == FighterAction.KnockedDown || fighter.Action == FighterAction.Thrown)
            {
                _pivot.gameObject.SetActive(false);
                ClearTrailIfActive();
                return;
            }

            _pivot.gameObject.SetActive(true);

            float facingSign = fighter.FacingRight ? 1f : -1f;
            float baseX = fighter.X / (float)MatchState.UnitsPerMeter;
            float baseY = fighter.Y / (float)MatchState.UnitsPerMeter;

            if (guardStance != BlockStance.None && fighter.Action != FighterAction.Attacking)
            {
                bool crouchGuard = guardStance == BlockStance.Crouching;
                float guardY = crouchGuard ? 0.30f : 0.62f;
                _pivot.position = new Vector3(baseX + facingSign * 0.42f, baseY + guardY, -0.22f);
                _pivot.rotation = Quaternion.Euler(0f, 0f, -facingSign * -16f);
                ClearTrailIfActive();
                _lastAttackTick = -1;
                return;
            }

            if (fighter.Action == FighterAction.ThrowAttempt || fighter.Action == FighterAction.Throwing)
            {
                float dir = fighter.Action == FighterAction.Throwing && fighter.ThrowBackward ? -facingSign : facingSign;
                _pivot.position = new Vector3(baseX + dir * 0.42f, baseY + 1.05f, -0.20f);
                _pivot.rotation = Quaternion.Euler(0f, 0f, -dir * 82f);
                ClearTrailIfActive();
                _lastAttackTick = -1;
                return;
            }

            bool isCrouchAttack = fighter.Action == FighterAction.Attacking && fighter.CurrentAttackStance == AttackStance.Crouching;
            bool isAirAttack = fighter.Action == FighterAction.Attacking && fighter.CurrentAttackStance == AttackStance.Airborne;
            bool isLow = fighter.Action == FighterAction.Crouching || fighter.Action == FighterAction.JumpSquat || isCrouchAttack;
            float handHeight = isCrouchAttack
                ? (fighter.CurrentMoveStrength == AttackStrength.Heavy ? 0.22f : 0.34f)
                : isAirAttack
                    ? 0.80f
                    : (isLow ? 0.65f : 1.05f);

            bool isAntiAir = fighter.Action == FighterAction.Attacking && fighter.CurrentMoveKind == MoveKind.SpecialAntiAir && fighter.CurrentMove != null;
            float antiAirLift = isAntiAir
                ? Mathf.Sin(Mathf.Clamp01(fighter.ActionTick / (float)(fighter.CurrentMove.ActiveEndTick + 6)) * Mathf.PI) * 0.85f
                : 0f;

            float pivotForward = isAirAttack && fighter.CurrentMoveStrength == AttackStrength.Medium ? 0.08f : 0.26f;
            _pivot.position = new Vector3(baseX + facingSign * pivotForward, baseY + handHeight + antiAirLift, -0.18f);

            float swingAngleDeg = SwordSwingArc.ComputeSwingAngle(fighter);
            _pivot.rotation = Quaternion.Euler(0f, 0f, -facingSign * swingAngleDeg);

            UpdateCapsuleTrail(fighter, settings, inHitstop);
        }

        private void UpdateAttachedTrail(FighterState fighter, FeelSettings settings, bool inHitstop)
        {
            if (_trail == null) return;

            if (fighter.Action != FighterAction.Attacking || fighter.CurrentMove == null)
            {
                ClearTrailIfActive();
                _lastAttackTick = -1;
                return;
            }

            MoveData move = fighter.CurrentMove;
            int tick = fighter.ActionTick;
            bool inActiveTicks = tick >= move.ActiveStartTick && tick <= move.ActiveEndTick;
            if (!inActiveTicks)
            {
                ClearTrailIfActive();
                _lastAttackTick = tick;
                return;
            }

            bool startingTrail = !_wasTrailing || tick < _lastAttackTick;
            if (startingTrail)
            {
                _trail.Clear();
                _wasTrailing = true;
            }

            if (inHitstop && _lastAttackTick == tick) return;
            _lastAttackTick = tick;

            StrengthFeelProfile profile = settings.GetProfile(fighter.CurrentMoveStrength);
            float widthScale = Mathf.Max(0.6f, profile.TrailWidthScale);
            float outerDist = 0.04f + BladeLength * (TrailInnerFraction + (1f - TrailInnerFraction) * widthScale);

            Vector3 basePos = _pivot.TransformPoint(new Vector3(0f, 0.04f + BladeLength * TrailInnerFraction, 0f));
            Vector3 tipPos = _pivot.TransformPoint(new Vector3(0f, outerDist, 0f));
            _trail.PushSample(tipPos, basePos);
            _trail.Rebuild(1f);
        }

        private void UpdateCapsuleTrail(FighterState fighter, FeelSettings settings, bool inHitstop)
        {
            if (_trail == null) return;

            if (fighter.Action != FighterAction.Attacking || fighter.CurrentMove == null)
            {
                ClearTrailIfActive();
                _lastAttackTick = -1;
                return;
            }

            MoveData move = fighter.CurrentMove;
            int tick = fighter.ActionTick;
            bool inTrailWindow = tick >= move.ActiveStartTick && tick <= move.ActiveEndTick + PostActiveTrailTicks;
            if (!inTrailWindow)
            {
                ClearTrailIfActive();
                _lastAttackTick = tick;
                return;
            }

            bool startingTrail = !_wasTrailing || tick < _lastAttackTick;
            if (startingTrail)
            {
                _trail.Clear();
                _wasTrailing = true;
            }

            if (inHitstop && _lastAttackTick == tick) return;
            _lastAttackTick = tick;

            StrengthFeelProfile profile = settings.GetProfile(fighter.CurrentMoveStrength);
            float widthScale = Mathf.Max(0.5f, profile.TrailWidthScale);
            float outerDist = BladeLength * (TrailInnerFraction + (1f - TrailInnerFraction) * widthScale);
            float facingSign = fighter.FacingRight ? 1f : -1f;
            float fade = tick > move.ActiveEndTick
                ? Mathf.Clamp01(1f - (float)(tick - move.ActiveEndTick) / (PostActiveTrailTicks + 1))
                : 1f;

            float currentDeg = SwordSwingArc.ComputeSwingAngle(fighter);
            if (startingTrail)
            {
                SwordSwingArc.GetSwingArc(fighter, out float startArcDeg, out _);
                float startDeg = tick == move.ActiveStartTick ? startArcDeg : currentDeg;
                PushAngleSample(startDeg, facingSign, outerDist);
                _lastTrailAngleDeg = startDeg;
            }

            float deltaDeg = currentDeg - _lastTrailAngleDeg;
            if (Mathf.Abs(deltaDeg) > 0.01f)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(deltaDeg) / MaxTrailAngleStepDeg));
                for (int s = 1; s <= steps; s++)
                {
                    float angle = Mathf.Lerp(_lastTrailAngleDeg, currentDeg, (float)s / steps);
                    PushAngleSample(angle, facingSign, outerDist);
                }

                _lastTrailAngleDeg = currentDeg;
            }

            _trail.Rebuild(fade);
        }

        private void PushAngleSample(float swingAngleDeg, float facingSign, float outerDist)
        {
            Quaternion rot = Quaternion.Euler(0f, 0f, -facingSign * swingAngleDeg);
            Vector3 dir = rot * Vector3.up;
            Vector3 basePos = _pivot.position + dir * (BladeLength * TrailInnerFraction);
            Vector3 tipPos = _pivot.position + dir * outerDist;
            basePos.z = -0.22f;
            tipPos.z = -0.22f;
            _trail.PushSample(tipPos, basePos);
        }

        private void ClearTrailIfActive()
        {
            if (_wasTrailing)
            {
                _wasTrailing = false;
                _trail?.Clear();
            }
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }
    }
}
