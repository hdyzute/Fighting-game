using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class SwordVisual : MonoBehaviour
    {
        private const float BladeLength = 0.9f;
        private const float TrailInnerFraction = 0.25f;
        private const float GuardAngleDeg = 22f;
        private const float MaxTrailAngleStepDeg = 8f;
        private const int PostActiveTrailTicks = 4;
        private static readonly Vector3 HandLocalOffset = new Vector3(0.02f, 0.04f, 0.02f);
        private static readonly Quaternion HandLocalRotation = Quaternion.Euler(0f, 0f, -90f);

        private Transform _pivot;
        private Transform _blade;
        private MeshRenderer _bladeRenderer;
        private Material _runtimeBladeMat;
        private SwordTrail _trail;
        private bool _wasTrailing;
        private int _lastAttackTick = -1;
        private float _lastTrailAngleDeg;

        public void Initialize(string label, Color trailColor, Material trailMaterial)
        {
            if (_pivot != null)
            {
                return;
            }

            GameObject pivotGo = new GameObject(label + "_SwordPivot");
            _pivot = pivotGo.transform;
            _pivot.SetParent(transform, false);

            GameObject bladeGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bladeGo.name = label + "_Blade";
            bladeGo.transform.SetParent(_pivot, false);
            bladeGo.transform.localPosition = new Vector3(0f, BladeLength * 0.5f, 0f);
            bladeGo.transform.localScale = new Vector3(0.065f, BladeLength, 0.035f);

            Collider col = bladeGo.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            _blade = bladeGo.transform;
            _bladeRenderer = bladeGo.GetComponent<MeshRenderer>();

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            _runtimeBladeMat = new Material(shader);
            Color steel = Color.Lerp(new Color(0.86f, 0.89f, 0.94f, 1f), trailColor, 0.18f);
            if (_runtimeBladeMat.HasProperty("_BaseColor")) _runtimeBladeMat.SetColor("_BaseColor", steel);
            if (_runtimeBladeMat.HasProperty("_Color")) _runtimeBladeMat.SetColor("_Color", steel);
            if (_bladeRenderer != null) _bladeRenderer.sharedMaterial = _runtimeBladeMat;

            GameObject trailGo = new GameObject(label + "_SwordTrail");
            trailGo.transform.position = Vector3.zero;
            trailGo.transform.rotation = Quaternion.identity;
            _trail = trailGo.AddComponent<SwordTrail>();
            _trail.Configure(trailColor, trailMaterial);
        }

        private void OnDestroy()
        {
            if (_runtimeBladeMat != null) Destroy(_runtimeBladeMat);
            if (_trail != null) Destroy(_trail.gameObject);
        }

        public void ResetVisual()
        {
            _wasTrailing = false;
            _lastAttackTick = -1;
            _trail?.Clear();
        }

        public void UpdateAttachedToHand(Transform rightHand, FighterState fighter, FeelSettings settings, bool inHitstop)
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
            _pivot.position = rightHand.TransformPoint(HandLocalOffset);
            _pivot.rotation = rightHand.rotation * HandLocalRotation;

            UpdateAttachedTrail(fighter, settings, inHitstop);
        }

        private void UpdateAttachedTrail(FighterState fighter, FeelSettings settings, bool inHitstop)
        {
            if (_trail == null)
            {
                return;
            }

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

            if (inHitstop && _lastAttackTick == tick)
            {
                return;
            }

            _lastAttackTick = tick;

            StrengthFeelProfile profile = settings.GetProfile(fighter.CurrentMoveStrength);
            float widthScale = Mathf.Max(0.5f, profile.TrailWidthScale);
            float outerDist = BladeLength * (TrailInnerFraction + (1f - TrailInnerFraction) * widthScale);

            Vector3 basePos = _pivot.TransformPoint(new Vector3(0f, BladeLength * TrailInnerFraction, 0f));
            Vector3 tipPos = _pivot.TransformPoint(new Vector3(0f, outerDist, 0f));
            _trail.PushSample(tipPos, basePos);
            _trail.Rebuild(1f);
        }

        public void UpdateFromState(FighterState fighter, BlockStance guardStance, FeelSettings settings, bool inHitstop)
        {
            if (_pivot == null)
            {
                return;
            }

            // Ẩn kiếm khi bị đánh văng / nằm gục / đang bị ném.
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
                // Dựng chéo che trước người.
                _pivot.rotation = Quaternion.Euler(0f, 0f, -facingSign * -16f);
                ClearTrailIfActive();
                _lastAttackTick = -1;
                return;
            }

            if (fighter.Action == FighterAction.ThrowAttempt || fighter.Action == FighterAction.Throwing)
            {
                // Vươn tay / chuôi kiếm ra trước khi ném.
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
            float handHeight;
            if (isCrouchAttack)
            {
                handHeight = fighter.CurrentMoveStrength == AttackStrength.Heavy ? 0.22f : 0.34f;
            }
            else if (isAirAttack)
            {
                handHeight = 0.80f;
            }
            else
            {
                handHeight = isLow ? 0.65f : 1.05f;
            }

            bool isAntiAir = fighter.Action == FighterAction.Attacking && fighter.CurrentMoveKind == MoveKind.SpecialAntiAir && fighter.CurrentMove != null;
            float antiAirLift = isAntiAir
                ? Mathf.Sin(Mathf.Clamp01(fighter.ActionTick / (float)(fighter.CurrentMove.ActiveEndTick + 6)) * Mathf.PI) * 0.85f
                : 0f;

            float pivotForward = isAirAttack && fighter.CurrentMoveStrength == AttackStrength.Medium ? 0.08f : 0.26f;
            _pivot.position = new Vector3(baseX + facingSign * pivotForward, baseY + handHeight + antiAirLift, -0.18f);

            // Góc kiếm tính thuần từ trạng thái logic (Action, CurrentMove, CurrentAttackStance, ActionTick).
            float swingAngleDeg = ComputeSwingAngle(fighter);
            // Xoay quanh trục Z: dương theo chiều vung về phía trước (quay phải => xoay âm Z).
            _pivot.rotation = Quaternion.Euler(0f, 0f, -facingSign * swingAngleDeg);

            UpdateTrail(fighter, settings, inHitstop);
        }

        private void UpdateTrail(FighterState fighter, FeelSettings settings, bool inHitstop)
        {
            if (_trail == null)
            {
                return;
            }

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

            // Bắt đầu đòn mới: xóa vệt cũ và đặt điểm neo ở góc khởi phát.
            bool startingTrail = !_wasTrailing || tick < _lastAttackTick;
            if (startingTrail)
            {
                _trail.Clear();
                _wasTrailing = true;
            }

            // Trong lúc đứng hình không thêm điểm trùng để giữ nguyên cung vệt chém.
            if (inHitstop && _lastAttackTick == tick)
            {
                return;
            }

            _lastAttackTick = tick;

            StrengthFeelProfile profile = settings.GetProfile(fighter.CurrentMoveStrength);
            float widthScale = Mathf.Max(0.5f, profile.TrailWidthScale);
            float outerDist = BladeLength * (TrailInnerFraction + (1f - TrailInnerFraction) * widthScale);
            float facingSign = fighter.FacingRight ? 1f : -1f;

            float fade = 1f;
            if (tick > move.ActiveEndTick)
            {
                int postTick = tick - move.ActiveEndTick;
                fade = Mathf.Clamp01(1f - (float)postTick / (PostActiveTrailTicks + 1));
            }

            float currentDeg = ComputeSwingAngle(fighter);

            if (startingTrail)
            {
                GetSwingArc(fighter, out float startArcDeg, out _);
                float startDeg = tick == move.ActiveStartTick
                    ? startArcDeg
                    : currentDeg;
                PushAngleSample(startDeg, facingSign, outerDist);
                _lastTrailAngleDeg = startDeg;
            }

            // Chèn các cặp điểm xoay quanh tâm kiếm sao cho hai cặp liền nhau cách nhau tối đa 8°.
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

        private static float ComputeSwingAngle(FighterState fighter)
        {
            if (fighter.Action != FighterAction.Attacking || fighter.CurrentMove == null)
            {
                if (fighter.Action == FighterAction.Hitstun || fighter.Action == FighterAction.AirHitstun || fighter.Action == FighterAction.KoLaunched)
                {
                    return -45f;
                }

                return GuardAngleDeg;
            }

            MoveData move = fighter.CurrentMove;
            int tick = fighter.ActionTick;

            GetSwingArc(fighter, out float windupTargetDeg, out float activeEndDeg);

            // Startup: kéo kiếm từ tư thế thủ về góc chuẩn bị.
            if (tick < move.ActiveStartTick)
            {
                int startupFrames = Mathf.Max(1, move.Startup - 1);
                float t = Mathf.Clamp01((float)tick / startupFrames);
                return Mathf.Lerp(GuardAngleDeg, windupTargetDeg, t);
            }

            // Active: vung thật nhanh qua cung chém, chia đều cho các tick active.
            if (tick <= move.ActiveEndTick)
            {
                float t = (float)(tick - move.ActiveStartTick + 1) / Mathf.Max(1, move.Active);
                return Mathf.Lerp(windupTargetDeg, activeEndDeg, Mathf.Clamp01(t));
            }

            // Recovery: theo đà nhẹ rồi thu về tư thế thủ.
            int recTick = tick - move.ActiveEndTick;
            float recT = Mathf.Clamp01((float)recTick / Mathf.Max(1, move.Recovery));
            float followThroughDeg = activeEndDeg + 12f;

            if (recT < 0.25f)
            {
                return Mathf.Lerp(activeEndDeg, followThroughDeg, recT / 0.25f);
            }

            return Mathf.Lerp(followThroughDeg, GuardAngleDeg, (recT - 0.25f) / 0.75f);
        }

        private static void GetSwingArc(FighterState fighter, out float windupDeg, out float activeEndDeg)
        {
            if (fighter.CurrentMoveKind == MoveKind.SpecialAntiAir)
            {
                // Chống nhảy: chém thẳng từ thấp vút lên trên đầu.
                windupDeg = 135f;
                activeEndDeg = -18f;
                return;
            }

            if (fighter.CurrentMoveKind == MoveKind.SpecialRush)
            {
                windupDeg = -55f;
                activeEndDeg = 108f;
                return;
            }

            if (fighter.CurrentMoveKind == MoveKind.SpecialProjectile || fighter.CurrentMoveKind == MoveKind.Super)
            {
                windupDeg = -45f;
                activeEndDeg = 90f;
                return;
            }

            AttackStrength strength = fighter.CurrentMoveStrength;
            if (fighter.CurrentAttackStance == AttackStance.Crouching)
            {
                if (strength == AttackStrength.Heavy)
                {
                    // Ngồi Mạnh: quét một vòng cung thấp ngang mặt sàn.
                    windupDeg = -15f;
                    activeEndDeg = 122f;
                }
                else if (strength == AttackStrength.Medium)
                {
                    windupDeg = 35f;
                    activeEndDeg = 110f;
                }
                else
                {
                    windupDeg = 55f;
                    activeEndDeg = 102f;
                }

                return;
            }

            if (fighter.CurrentAttackStance == AttackStance.Airborne)
            {
                if (strength == AttackStrength.Medium)
                {
                    // Không Vừa: chém vòng từ sau lưng xuống dưới và ra trước (cross-up).
                    windupDeg = -115f;
                    activeEndDeg = 145f;
                }
                else if (strength == AttackStrength.Heavy)
                {
                    windupDeg = 10f;
                    activeEndDeg = 160f;
                }
                else
                {
                    windupDeg = 30f;
                    activeEndDeg = 145f;
                }

                return;
            }

            // Đòn đứng: cung vung 150° như cũ.
            windupDeg = strength == AttackStrength.Heavy ? -72f
                : strength == AttackStrength.Medium ? -62f
                : -52f;
            activeEndDeg = windupDeg + 150f;
        }
    }
}
