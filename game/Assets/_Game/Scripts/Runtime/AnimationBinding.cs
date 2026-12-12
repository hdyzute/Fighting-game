using UnityEngine;

namespace GamePK.Runtime
{
    [CreateAssetMenu(fileName = "AnimBinding", menuName = "GamePK/Animation Binding")]
    public sealed class AnimationBinding : ScriptableObject
    {
        public AnimationSlot Slot = AnimationSlot.Idle;
        public AnimationClip Clip;
        public float StartTime;
        public float ImpactTime;
        public float EndTime;
        public bool Loop;

        public float EffectiveEndTime
        {
            get
            {
                if (EndTime > StartTime)
                {
                    return EndTime;
                }

                return Clip != null ? Clip.length : StartTime;
            }
        }
    }
}
