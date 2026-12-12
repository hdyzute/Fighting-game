using System;
using UnityEngine;

namespace GamePK.Runtime
{
    [CreateAssetMenu(fileName = "FighterAnimationSet", menuName = "GamePK/Fighter Animation Set")]
    public sealed class FighterAnimationSet : ScriptableObject
    {
        public AnimationBinding[] Bindings = Array.Empty<AnimationBinding>();

        public AnimationBinding GetDirectBinding(AnimationSlot slot)
        {
            if (Bindings == null)
            {
                return null;
            }

            for (int i = 0; i < Bindings.Length; i++)
            {
                AnimationBinding binding = Bindings[i];
                if (binding != null && binding.Slot == slot)
                {
                    return binding;
                }
            }

            return null;
        }

        public AnimationBinding Resolve(AnimationSlot slot)
        {
            return AnimationStateResolver.ResolveBindingWithFallback(slot, GetDirectBinding);
        }
    }
}
