using _Scripts.Runtime.Utilities;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    public abstract class StatusEffectAssetSO<TOwner> : ObjectAssetSO<StatusEffect<TOwner>> where TOwner : IStatusEffectOwner<TOwner>
    {
        [field: SerializeReference] public StatusEffect<TOwner> Effect { get; private set; }
    }
}