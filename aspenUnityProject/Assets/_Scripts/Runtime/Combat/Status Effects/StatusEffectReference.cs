using _Scripts.Runtime.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    [System.Serializable]
    public class StatusEffectReference<TOwner> : ObjectReference<StatusEffect<TOwner>, StatusEffectAssetSO<TOwner>> where TOwner : IStatusEffectOwner<TOwner>
    {
        public StatusEffectReference() : base((StatusEffect<TOwner>)null)
        {
        }

        public StatusEffectReference(StatusEffect<TOwner> inlineVersion) : base(inlineVersion)
        {
        }

        public StatusEffectReference(StatusEffectAssetSO<TOwner> assetVersion) : base(assetVersion)
        {
        }
    }
}
