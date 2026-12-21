using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class HuntEffect : StatusEffect<Unit>, IHasBuffType
    {
        public BuffType BuffType => BuffType.Debuff;
        public override bool AllowMultiple => false;

        [SerializeField] private int _maxStacks = 2;
        [SerializeField] private float _additionalDamagePercentPerStack = 0.1f;
        
        public HuntEffect()
        {
            DisplayName = "Hunt";
        }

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

            AbilityCause replayCause = new AbilityCause(
                attacker,
                affectedTile,
                originalCause.SourceAbility,
                false); // Not the original attack anymore since its replayed
            
            ExecuteAbilityState abilityState = new ExecuteAbilityState(CombatManager.StateMachine, CombatManager, replayCause);
            var deduplicationKey = (typeof(HuntEffect), originalCause);
            CombatManager.ProcessReactionsState.QueueReactionOnce(deduplicationKey, abilityState);
        }
    }
}
