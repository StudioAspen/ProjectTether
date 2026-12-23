using System.Collections.Generic;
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

        public AssaultStanceEffect()
        {
            DisplayName = "Assault Stance";
        }

        private protected override void OnApply()
        {
            CombatManager.OnUnitDamaged += OnUnitDamaged;
        }

        public override void OnRemove()
        {
            CombatManager.OnUnitDamaged -= OnUnitDamaged;
        }

        private void OnUnitDamaged(ResolvedDamageResult result)
        {
            if (result.Cause is not AbilityCause cause)
                return;

            if (!ReferenceEquals(cause.Caster, Owner))
                return;

            // Replayed attacks don't count
            if (!cause.IsOriginal)
                return;

            result.Target.StatusEffects.ApplyStatusEffect(_huntEffect, cause);
        }

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            values["incomingDamagePerStack"] = 0f;
            if (_huntEffect != null)
                values["incomingDamagePerStack"] = _huntEffect.AdditionalDamagePercentPerStack;

            return values;
        }
    }
}
