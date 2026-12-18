using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class HuntEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;

        [SerializeField] private int _maxStacks = 2;
        [SerializeField] private float _additionalDamagePercentPerStack = 0.1f;
        
        private protected override void OnApply()
        {
            IncreaseIncomingDamage();
        }

        public override void OnRemove()
        {
            Owner.IncomingDamageMultiplier.ClearBuffsFromSource(this);
        }

        private protected override void OnStack(StatusEffect<Unit> effect, IStatusEffectSource source)
        {
            base.OnStack(effect, source);
            
            if (StackCount >= _maxStacks + 1)
            {
                ReplayAttacks();
                RemoveSelfFromOwner();
                return;
            }

            IncreaseIncomingDamage();
        }

        private void IncreaseIncomingDamage()
        {
            Owner.IncomingDamageMultiplier.AddFlatAmount(_additionalDamagePercentPerStack, this);
        }
        
        private void ReplayAttacks()
        {
            
        }
    }
}