using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [System.Serializable]
    public class BasicAttackWithUnitTileEffect : OneShotStatusEffect<Tile>
    {
        [SerializeField] private AttackStatType _type;
        [SerializeField] private Element _element;
        // Ability effects are rebuilt for each resolution. A float copies by value and
        // avoids BuffableFloat's source tracking and deep cloning.
        public float PowerMultiplier { get; private set; } = 1f;

        internal void SetPowerMultiplier(float multiplier)
        {
            PowerMultiplier = multiplier;
        }
        
        private protected override void Execute()
        {
            if (Cause.Source is not Unit attacker)
                return;
            
            var targets = new List<Unit>(Owner.Units);
            foreach (Unit target in targets)
                attacker.PerformBasicAttack(target, _type, _element, Cause, GetPower(attacker));
        }

        public float GetPower(Unit attacker)
        {
            float power = attacker.GetBasicAttackPower(_type);
            return power * PowerMultiplier;
        }

        public void SetElement(Element element)
        {
            _element = element;
        }
    }
}
