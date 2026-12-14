using System;
using UnityEngine;

namespace GamePK.Runtime
{
    [Serializable]
    public struct FighterMaterialOverride
    {
        public string sourceMaterialName;
        public Material targetMaterial;

        public FighterMaterialOverride(string sourceName, Material targetMat)
        {
            sourceMaterialName = sourceName;
            targetMaterial = targetMat;
        }
    }

    [CreateAssetMenu(fileName = "FighterVisualProfile", menuName = "GamePK/Fighter Visual Profile")]
    public sealed class FighterVisualProfile : ScriptableObject
    {
        [SerializeField] private GameObject modelPrefab;
        [SerializeField] private FighterAnimationSet animationSet;
        [SerializeField, Min(0.01f)] private float displayScale = 1f;
        [SerializeField, Min(0f)] private float targetHeightMeters = 1.70f;
        [SerializeField] private Vector3 swordLocalOffset = new Vector3(0.015f, 0.085f, -0.02f);
        [SerializeField] private Vector3 swordLocalEulerAngles = new Vector3(-90f, 0f, 0f);
        [SerializeField] private float modelYawOffsetDeg;
        [SerializeField] private bool useJianSword;
        [SerializeField] private bool enableSwordFinger;
        [SerializeField] private bool enableSpringBones;
        [SerializeField] private Material bodyMaterial;
        [SerializeField] private Material jointsMaterial;
        [SerializeField] private FighterMaterialOverride[] materialOverrides;
        [SerializeField] private Color fallbackLitColor = new Color(0.95f, 0.96f, 0.99f, 1f);
        [SerializeField] private Color fallbackShadowColor = new Color(0.52f, 0.58f, 0.72f, 1f);
        [SerializeField] private Color fallbackOutlineColor = new Color(0.06f, 0.06f, 0.09f, 1f);

        public GameObject ModelPrefab => modelPrefab;
        public FighterAnimationSet AnimationSet => animationSet;
        public float DisplayScale => displayScale > 0.01f ? displayScale : 1f;
        public float TargetHeightMeters => targetHeightMeters;
        public Vector3 SwordLocalOffset => swordLocalOffset;
        public Vector3 SwordLocalEulerAngles => swordLocalEulerAngles;
        public Quaternion SwordLocalRotation => Quaternion.Euler(swordLocalEulerAngles);
        public float ModelYawOffsetDeg => modelYawOffsetDeg;
        public bool UseJianSword => useJianSword;
        public bool EnableSwordFinger => enableSwordFinger;
        public bool EnableSpringBones => enableSpringBones;
        public Material BodyMaterial => bodyMaterial;
        public Material JointsMaterial => jointsMaterial;
        public FighterMaterialOverride[] MaterialOverrides => materialOverrides;
        public Color FallbackLitColor => fallbackLitColor;
        public Color FallbackShadowColor => fallbackShadowColor;
        public Color FallbackOutlineColor => fallbackOutlineColor;

        public void Configure(
            GameObject model,
            FighterAnimationSet animSet,
            float scale,
            Material bodyMat,
            Material jointsMat)
        {
            modelPrefab = model;
            animationSet = animSet;
            displayScale = scale > 0.01f ? scale : 1f;
            bodyMaterial = bodyMat;
            jointsMaterial = jointsMat;
        }

        public void ConfigureCharacterVisuals(
            float targetHeight,
            float computedScale,
            Vector3 swordOffset,
            Vector3 swordEuler,
            bool springBones,
            FighterMaterialOverride[] overrides,
            float yawOffsetDeg = 0f,
            bool jianSword = false,
            bool swordFinger = false)
        {
            targetHeightMeters = Mathf.Max(0f, targetHeight);
            displayScale = computedScale > 0.01f ? computedScale : 1f;
            swordLocalOffset = swordOffset;
            swordLocalEulerAngles = swordEuler;
            modelYawOffsetDeg = yawOffsetDeg;
            useJianSword = jianSword;
            enableSwordFinger = swordFinger;
            enableSpringBones = springBones;
            materialOverrides = overrides;
        }

        public bool Validate(string sideLabel, out string error)
        {
            string side = string.IsNullOrEmpty(sideLabel) ? "Fighter" : sideLabel;

            if (modelPrefab == null)
            {
                error = $"{side}: missing ModelPrefab in FighterVisualProfile '{name}'.";
                return false;
            }

            Animator animator = modelPrefab.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                error = $"{side}: ModelPrefab '{modelPrefab.name}' is missing an Animator component.";
                return false;
            }

            if (animator.avatar == null || !animator.avatar.isHuman)
            {
                error = $"{side}: ModelPrefab '{modelPrefab.name}' Animator is missing a Humanoid Avatar.";
                return false;
            }

            if (animationSet == null)
            {
                error = $"{side}: missing FighterAnimationSet in FighterVisualProfile '{name}'.";
                return false;
            }

            if (animationSet.Resolve(AnimationSlot.Idle)?.Clip == null)
            {
                error = $"{side}: FighterAnimationSet '{animationSet.name}' is missing an Idle AnimationClip.";
                return false;
            }

            error = null;
            return true;
        }
    }
}
