
namespace _Scripts.Runtime.Combat.Status_Effects
{
    public abstract class OneShotStatusEffect<TOwner> : 
        StatusEffectSO<TOwner> where TOwner : IStatusEffectOwner<TOwner>
    {
        private protected override void OnApply()
        {
            Execute();
            RemoveSelfFromOwner();
        }
        
        private protected abstract void Execute();

        public override void OnRemove()
        {
            
        }
    }
}