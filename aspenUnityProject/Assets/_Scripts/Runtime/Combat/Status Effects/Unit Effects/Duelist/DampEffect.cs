using _Scripts.Runtime.Combat.Status_Effects.Tile_Effects;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public class DampEffect : ElementAffinityOverrideEffect
    {
        public override StatusEffectType Type => StatusEffectType.Debuff;
        public override bool IsStackable => false;
    }
    
    [System.Serializable]
    public class DampPowerBonus : DamagePowerBonus
    {
        [SerializeField] private int _bonus = 10;

        public override int GetBonus(Unit target, CombatCause cause)
        {
            return target.StatusEffects.HasEffect<DampEffect>() ? _bonus : 0;
        }
    }
}
