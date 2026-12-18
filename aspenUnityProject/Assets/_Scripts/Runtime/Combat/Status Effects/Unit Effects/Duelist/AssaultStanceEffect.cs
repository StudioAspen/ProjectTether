using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class AssaultStanceEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;
        public override bool IsStackable => false;

        [SerializeField] private HuntEffect _huntEffect;
        
        private protected override void OnApply()
        {
            Owner.OnBasicAttack += OnBasicAttack;
        }

        public override void OnRemove()
        {
            Owner.OnBasicAttack -= OnBasicAttack;
        }
        
        private void OnBasicAttack(ResolvedDamageResult result)
        {
            ApplyHunt(result.Target);
        }
        
        private void ApplyHunt(Unit target)
        {
            target.StatusEffects.ApplyStatusEffect(_huntEffect, Owner);
        }
    }
}