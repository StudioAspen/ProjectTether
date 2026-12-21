using _Scripts.Runtime.Utilities;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    public abstract class StatusEffectAssetSO<TOwner> : ObjectAssetSO<StatusEffect<TOwner>> where TOwner : IStatusEffectOwner<TOwner>
    {
    }
}
