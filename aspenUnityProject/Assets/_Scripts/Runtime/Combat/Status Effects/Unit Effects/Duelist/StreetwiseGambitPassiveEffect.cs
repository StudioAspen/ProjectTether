using System.Collections.Generic;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class StreetwiseGambitPassiveEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;
        public override bool IsStackable => false;
        public override bool ShowStacks => true;

        [SerializeField] private float _strengthIncreasePerKill = 0.3f;

        private bool _hasTakenDamage;
        private float StrengthBonus => _strengthIncreasePerKill * StackCount;

        public StreetwiseGambitPassiveEffect()
        {
            DisplayName = "Streetwise Gambit";
        }

        private protected override void OnApply()
        {
            _hasTakenDamage = false;
            StackCount = 0;

            Owner.Health.OnDamaged += OnDamaged;
            CombatManager.OnUnitKilled += OnUnitKilled;
        }

        public override void OnRemove()
        {
            Owner.Health.OnDamaged -= OnDamaged;
            CombatManager.OnUnitKilled -= OnUnitKilled;
            Owner.Stats[Stat.STR].ClearBuffsFromSource(this);
        }

        private void OnDamaged(int damage)
        {
            if (damage > 0)
                _hasTakenDamage = true;
        }

        private void OnUnitKilled(ResolvedDamageResult result)
        {
            if (_hasTakenDamage || result.Cause == null || !ReferenceEquals(result.Cause.Source, Owner))
                return;

            if (result.Target.Data.Faction == Owner.Data.Faction)
                return;

            StackCount++;
            BuffableFloat strength = Owner.Stats[Stat.STR];
            // Apply after the class's flat stat bonuses.
            strength.ClearBuffsFromSource(this);
            strength.AddMultiplier(1f + StrengthBonus, this, 1);
        }

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            values["strengthBonus"] = StrengthBonus;
            values["strengthPerKill"] = _hasTakenDamage ? 0f : _strengthIncreasePerKill;
            return values;
        }
    }
}
