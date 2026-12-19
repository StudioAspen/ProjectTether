using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Tiles;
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

        private protected override void OnStack(StatusEffect<Unit> effect, CombatCause cause)
        {
            base.OnStack(effect, cause);
            
            if (StackCount >= _maxStacks + 1)
            {
                ReplayAttack();
                RemoveSelfFromOwner();
                return;
            }

            IncreaseIncomingDamage();
        }

        private void IncreaseIncomingDamage()
        {
            Owner.IncomingDamageMultiplier.AddFlatAmount(_additionalDamagePercentPerStack, this);
        }
        
        private void ReplayAttack()
        {
            if (Cause is not AbilityCause originalCause)
                return;

            Unit attacker = originalCause.Caster;
            Tile affectedTile = Owner.Tile;
            CombatManager manager = attacker.CombatManager;

            AbilityCause replayCause = new AbilityCause(
                attacker,
                affectedTile,
                originalCause.Ability,
                false); // Not the original attack anymore since its replayed
            
            ExecuteAbilityState abilityState = new ExecuteAbilityState(manager.StateMachine, manager, replayCause);
            var deduplicationKey = (typeof(HuntEffect), originalCause, affectedTile);
            manager.ProcessReactionsState.QueueReactionOnce(deduplicationKey, abilityState);
        }
    }
}