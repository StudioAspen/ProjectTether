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
        
        private protected override void Execute()
        {
            if (Cause.Source is not Unit attacker)
                return;
            
            var targets = new List<Unit>(Owner.Units);
            foreach (Unit target in targets)
                attacker.PerformBasicAttack(target, _type, _element, Cause);
        }

        public void SetElement(Element element)
        {
            _element = element;
        }
    }
}
