using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [System.Serializable]
    public class BasicAttackWithUnitTileEffect : UnitTargetedTileEffect
    {
        [SerializeField] private float _power = 10f;
        [SerializeField] private AttackStatType _type;
        [SerializeField] private Element _element;
        // Ability effects are rebuilt for each resolution. A float copies by value and
        // avoids BuffableFloat's source tracking and deep cloning.
        public float PowerMultiplier { get; private set; } = 1f;

        internal void SetPowerMultiplier(float multiplier)
        {
            PowerMultiplier = multiplier;
        }
        
        private protected override void ExecuteOnUnit(Unit target)
        {
            if (Cause.Source is Unit attacker)
                attacker.PerformBasicAttack(target, GetPower(), _type, _element, Cause);
        }

        public float GetPower()
        {
            return _power * PowerMultiplier;
        }

        public void SetElement(Element element)
        {
            _element = element;
        }
    }
}
