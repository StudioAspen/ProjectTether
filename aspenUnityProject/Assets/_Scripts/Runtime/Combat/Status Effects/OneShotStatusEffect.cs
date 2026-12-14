
namespace _Scripts.Runtime.Combat.Status_Effects
{
    public abstract class OneShotStatusEffect<TOwner> : 
        StatusEffect<TOwner> where TOwner : IStatusEffectOwner<TOwner>
    {
        public override bool AllowMultiple => true;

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
