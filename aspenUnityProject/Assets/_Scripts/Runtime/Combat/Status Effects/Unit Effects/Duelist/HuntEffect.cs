using System.Collections.Generic;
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
        public float AdditionalDamagePercentPerStack => _additionalDamagePercentPerStack;
        private float IncomingDamageBonus => AdditionalDamagePercentPerStack * StackCount;

        public HuntEffect()
        {
            DisplayName = "Hunt";
        }

        private protected override void OnApply()
        {
            UpdateIncomingDamageBonus();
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

            UpdateIncomingDamageBonus();
        }

        private void UpdateIncomingDamageBonus()
        {
            Owner.IncomingDamageMultiplier.ClearBuffsFromSource(this);
            Owner.IncomingDamageMultiplier.AddFlatAmount(IncomingDamageBonus, this);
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

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            values["incomingDamageBonus"] = IncomingDamageBonus;
            values["incomingDamagePerStack"] = _additionalDamagePercentPerStack;
            values["maxStacks"] = _maxStacks;
            values["stacksUntilReplay"] = Mathf.Max(0, _maxStacks + 1 - StackCount);
            return values;
        }
    }
}
