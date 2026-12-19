namespace _Scripts.Runtime.Combat.Status_Effects
{
    public interface IStatusEffectOwner<TOwner> where TOwner : IStatusEffectOwner<TOwner>
    {
        CombatManager CombatManager { get; }
        StatusEffectContainer<TOwner> StatusEffects { get; }
    }
}
