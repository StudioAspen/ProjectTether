using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    public abstract class StatusEffectAssetSO<TOwner> : ScriptableObject where TOwner : IStatusEffectOwner<TOwner>
    {
        [field: SerializeReference] public StatusEffect<TOwner> Effect { get; private set; }
    }
}