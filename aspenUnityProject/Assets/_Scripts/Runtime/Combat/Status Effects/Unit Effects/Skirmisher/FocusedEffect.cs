using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Skirmisher
{
    [System.Serializable]
    public class FocusedEffect : StatusEffect<Unit>, IAbilityModifier, IHasBuffType
    {
        public BuffType BuffType => BuffType.Buff;
        public override bool AllowMultiple => false;
        public override bool IsStackable => false;

        [SerializeField, Min(0f)] private float _accuracyBonus = 0.15f;

        public FocusedEffect()
        {
            DisplayName = "Focused";
        }

        private protected override void OnApply()
        {
            Owner.OnAbilityStartedCasting += OnAbilityStartedCasting;
        }

        public override void OnRemove()
        {
            Owner.OnAbilityStartedCasting -= OnAbilityStartedCasting;
        }

        public void ModifyAbility(ResolvedAbility ability)
        {
            ability.AddAccuracy(_accuracyBonus);
        }

        private void OnAbilityStartedCasting(ExecuteAbilityState state)
        {
            RemoveSelfFromOwner();
        }

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            values["accuracyBonus"] = _accuracyBonus;
            return values;
        }
    }
}
