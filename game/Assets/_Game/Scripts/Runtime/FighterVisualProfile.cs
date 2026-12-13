using UnityEngine;

namespace GamePK.Runtime
{
    [CreateAssetMenu(fileName = "FighterVisualProfile", menuName = "GamePK/Fighter Visual Profile")]
    public sealed class FighterVisualProfile : ScriptableObject
    {
        [SerializeField] private GameObject modelPrefab;
        [SerializeField] private FighterAnimationSet animationSet;
        [SerializeField, Min(0.01f)] private float displayScale = 1f;
        [SerializeField] private Material bodyMaterial;
        [SerializeField] private Material jointsMaterial;

        public GameObject ModelPrefab => modelPrefab;
        public FighterAnimationSet AnimationSet => animationSet;
        public float DisplayScale => displayScale > 0.01f ? displayScale : 1f;
        public Material BodyMaterial => bodyMaterial;
        public Material JointsMaterial => jointsMaterial;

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
