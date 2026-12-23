using System.Collections.Generic;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Skirmisher
{
    [System.Serializable]
    public class NimbleEffect : StatusEffect<Unit>, IHasBuffType
    {
        public BuffType BuffType => BuffType.Buff;
        public override bool AllowMultiple => false;

        [SerializeField] private float _strengthPercentIncreasePerStack = 0.05f;
        [SerializeField] private float _dodgeChancePerStack = 0.075f;

        public float StrengthBonusPerStack => _strengthPercentIncreasePerStack;
        public float DodgeBonusPerStack => _dodgeChancePerStack;
        private float StrengthBonus => StrengthBonusPerStack * StackCount;
        private float DodgeBonus => DodgeBonusPerStack * StackCount;

        public NimbleEffect()
        {
            DisplayName = "Nimble";
        }

        private protected override void OnApply()
        {
            UpdateStats();
        }

        private protected override void OnStack(StatusEffect<Unit> effect, CombatCause cause)
        {
            base.OnStack(effect, cause);
            UpdateStats();
        }

        public void RemoveStack()
        {
            if (StackCount <= 0)
                return;

            StackCount--;
            if (StackCount == 0)
                RemoveSelfFromOwner();
            else
                UpdateStats();
        }

        public override void OnRemove()
        {
            Owner.Stats[Stat.STR].ClearBuffsFromSource(this);
            Owner.DodgeChance.ClearBuffsFromSource(this);
        }

        private void UpdateStats()
        {
            BuffableFloat strength = Owner.Stats[Stat.STR];
            strength.ClearBuffsFromSource(this);
            strength.AddMultiplier(1f + StrengthBonus, this, 1);

            Owner.DodgeChance.ClearBuffsFromSource(this);
            Owner.DodgeChance.AddFlatAmount(DodgeBonus, this);
        }

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            values["strengthBonus"] = StrengthBonus;
            values["dodgeBonus"] = DodgeBonus;
            values["strengthPerStack"] = _strengthPercentIncreasePerStack;
            values["dodgePerStack"] = _dodgeChancePerStack;
            return values;
        }
    }
}
