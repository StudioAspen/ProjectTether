using _Scripts.Runtime.Combat.Combat_Actions;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    public abstract class OneShotStatusEffect<TOwner> : 
        StatusEffectSO<TOwner> where TOwner : IStatusEffectOwner<TOwner>
    {
        private protected override void OnApply(ActionResolution resolution)
        {
            Execute(resolution);
            RemoveSelfFromOwner();
        }
        
        private protected abstract void Execute(ActionResolution resolution);

        public override void OnRemove()
        {
            
        }
    }
}