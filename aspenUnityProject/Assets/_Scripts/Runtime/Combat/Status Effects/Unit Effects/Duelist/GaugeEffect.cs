using _Scripts.Runtime.Combat.Status_Effects.Tile_Effects;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public class GaugeEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;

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
    }

    [System.Serializable]
    public class GaugePowerBonus : DamagePowerBonus
    {
        [SerializeField] private int _bonusPerStack = 10;

        public override int GetBonus(Unit target, CombatCause cause)
        {
            if (cause?.Source is not Unit source)
                return 0;

            foreach (StatusEffect<Unit> effect in source.StatusEffects.Effects)
            {
                if (effect is GaugeEffect gauge)
                    return gauge.StackCount * _bonusPerStack;
            }

            return 0;
        }
    }
}
