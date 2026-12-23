using System.Collections.Generic;
using _Scripts.Runtime.Combat.Status_Effects.Tile_Effects;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public class GaugeEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;

        [SerializeField] private int _bonusPerStack = 10;
        public int PowerBonus => StackCount * _bonusPerStack;

        public GaugeEffect()
        {
            DisplayName = "Gauge";
        }

        private protected override void OnApply()
        {

        }

        public override void OnRemove()
        {

        }

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            values["powerPerStack"] = _bonusPerStack;
            values["powerBonus"] = PowerBonus;
            return values;
        }
    }

    [System.Serializable]
    public class GaugePowerBonus : DamagePowerBonus
    {
        public override int GetBonus(Unit target, CombatCause cause)
        {
            if (cause == null || cause.Source is not Unit source)
                return 0;

            GaugeEffect gauge = source.StatusEffects.GetEffect<GaugeEffect>();
            if (gauge == null)
                return 0;

            return gauge.PowerBonus;
        }
    }
}
