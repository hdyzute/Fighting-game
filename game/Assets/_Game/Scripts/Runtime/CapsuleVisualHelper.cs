using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    internal static class CapsuleVisualHelper
    {
        private const float BaseCapsuleWidth = 0.75f;
        private const float StandingCapsuleScaleY = 0.9f;
        private const float CrouchingCapsuleScaleY = 0.55f;
        private const float UnitsToMeters = 1f / MatchState.UnitsPerMeter;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public static void ApplyCapsule(
            Transform target,
            MeshRenderer renderer,
            MaterialPropertyBlock propBlock,
            Color baseColor,
            FighterState fighter,
            float squash,
            FeelSettings settings,
            bool inHitstop)
        {
            if (target == null)
            {
                return;
            }

            float xMeters = fighter.X * UnitsToMeters;
            float yMeters = fighter.Y * UnitsToMeters;
            float facingSign = fighter.FacingRight ? 1f : -1f;
            bool isLow = IsLowStance(fighter);

            if (fighter.Action == FighterAction.KnockedDown)
            {
                target.localScale = new Vector3(BaseCapsuleWidth, StandingCapsuleScaleY, BaseCapsuleWidth);
                target.rotation = Quaternion.Euler(0f, 0f, fighter.FacingRight ? 90f : -90f);
                target.position = new Vector3(xMeters, BaseCapsuleWidth * 0.5f, 0f);
            }
            else if (fighter.Action == FighterAction.Thrown)
            {
                float t = Mathf.Clamp01(fighter.ActionTick / (float)CombatConfig.ThrowAnimTicks);
                float arcX = Mathf.Lerp(fighter.ThrowStartX * UnitsToMeters, fighter.ThrowTargetX * UnitsToMeters, t);
                float arcY = Mathf.Sin(t * Mathf.PI) * 1.45f;
                float spinDir = fighter.ThrowBackward ? -facingSign : facingSign;
                target.localScale = new Vector3(BaseCapsuleWidth, StandingCapsuleScaleY, BaseCapsuleWidth);
                target.rotation = Quaternion.Euler(0f, 0f, -spinDir * Mathf.Lerp(0f, 90f, t));
                target.position = new Vector3(arcX, arcY + Mathf.Lerp(StandingCapsuleScaleY, BaseCapsuleWidth * 0.5f, t), 0f);
            }
            else
            {
                float baseScaleY = isLow ? CrouchingCapsuleScaleY : StandingCapsuleScaleY;
                float scaleX = BaseCapsuleWidth;
                float scaleY = baseScaleY;
                float scaleZ = BaseCapsuleWidth;
                float forwardLeanOffset = 0f;

                if (squash > 0.001f)
                {
                    scaleX = BaseCapsuleWidth * (1f - squash);
                    scaleY = baseScaleY * (1f + squash * 0.5f);
                    scaleZ = BaseCapsuleWidth * (1f + squash * 0.35f);
                }
                else if (AttackSystem.GetPhase(fighter) == AttackPhase.Active)
                {
                    float stretch = settings.ActiveStretchPercent;
                    scaleX = BaseCapsuleWidth * (1f + stretch);
                    scaleY = baseScaleY * (1f - stretch * 0.25f);
                    forwardLeanOffset = facingSign * 0.06f;
                }
                else if (fighter.Action == FighterAction.ThrowAttempt &&
                         fighter.ActionTick >= CombatConfig.ThrowStartup &&
                         fighter.ActionTick <= CombatConfig.ThrowStartup + CombatConfig.ThrowActive - 1)
                {
                    forwardLeanOffset = facingSign * 0.14f;
                }
                else if (fighter.Action == FighterAction.Throwing)
                {
                    float t = Mathf.Clamp01(fighter.ActionTick / (float)CombatConfig.ThrowAnimTicks);
                    float dir = fighter.ThrowBackward ? -facingSign : facingSign;
                    forwardLeanOffset = dir * Mathf.Sin(t * Mathf.PI) * 0.18f;
                }

                target.localScale = new Vector3(scaleX, scaleY, scaleZ);

                float visualOffsetY = 0f;
                if (fighter.Action == FighterAction.KoLaunched)
                {
                    float tumbleDeg = Mathf.Clamp(fighter.ActionTick * 4.5f, 0f, 85f);
                    target.rotation = Quaternion.Euler(0f, 0f, fighter.FacingRight ? tumbleDeg : -tumbleDeg);
                }
                else if (fighter.Action == FighterAction.Attacking &&
                         fighter.CurrentMoveKind == MoveKind.SpecialRush &&
                         fighter.CurrentMove != null &&
                         fighter.ActionTick >= fighter.CurrentMove.ForwardStartTick &&
                         fighter.ActionTick <= fighter.CurrentMove.ForwardEndTick)
                {
                    target.rotation = Quaternion.Euler(0f, 0f, -facingSign * 24f);
                }
                else if (fighter.Action == FighterAction.Attacking &&
                         fighter.CurrentMoveKind == MoveKind.SpecialAntiAir &&
                         fighter.CurrentMove != null)
                {
                    float riseT = Mathf.Clamp01(fighter.ActionTick / (float)(fighter.CurrentMove.ActiveEndTick + 6));
                    visualOffsetY = Mathf.Sin(riseT * Mathf.PI) * 0.85f;
                    target.rotation = Quaternion.Euler(0f, 0f, -facingSign * 10f);
                }
                else
                {
                    target.rotation = Quaternion.identity;
                }

                target.position = new Vector3(xMeters + forwardLeanOffset, yMeters + visualOffsetY + scaleY, 0f);
            }

            if (renderer != null && propBlock != null)
            {
                bool flashWhite = (inHitstop && fighter.WasHitInCurrentHitstop) || SpecialSystem.IsInvulnerable(fighter);
                Color tint = flashWhite ? Color.Lerp(baseColor, Color.white, 0.72f) : baseColor;
                propBlock.SetColor(BaseColorId, tint);
                propBlock.SetColor(ColorId, tint);
                renderer.SetPropertyBlock(propBlock);
            }
        }

        public static void UpdateBlockShield(
            GameObject blockShield,
            FighterState fighter,
            FeelSettings settings,
            bool inHitstop)
        {
            if (blockShield == null)
            {
                return;
            }

            bool showShield = inHitstop && fighter.WasBlockedInCurrentHitstop;
            blockShield.SetActive(showShield);
            if (!showShield)
            {
                return;
            }

            bool isLow = IsLowStance(fighter);
            float xMeters = fighter.X * UnitsToMeters;
            float yMeters = fighter.Y * UnitsToMeters;
            float facingSign = fighter.FacingRight ? 1f : -1f;
            float shieldW = settings.BlockShieldWidth > 0f ? settings.BlockShieldWidth : 0.25f;
            float shieldH = settings.BlockShieldHeight > 0f ? settings.BlockShieldHeight : 1.25f;
            if (isLow)
            {
                shieldH *= 0.72f;
            }

            float shieldCenterY = yMeters + (isLow ? 0.58f : 0.95f);
            blockShield.transform.position = new Vector3(xMeters + facingSign * 0.52f, shieldCenterY, -0.30f);
            blockShield.transform.localScale = new Vector3(shieldW, shieldH, 1f);
        }

        private static bool IsLowStance(FighterState fighter)
        {
            return fighter.Action == FighterAction.Crouching ||
                   fighter.Action == FighterAction.JumpSquat ||
                   (fighter.Action == FighterAction.Attacking && fighter.CurrentAttackStance == AttackStance.Crouching) ||
                   (fighter.Action == FighterAction.Blockstun && fighter.IsCrouchBlocking);
        }
    }
}
