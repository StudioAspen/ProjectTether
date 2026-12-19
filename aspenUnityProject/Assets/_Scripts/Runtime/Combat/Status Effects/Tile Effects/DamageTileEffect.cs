using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using LBG;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [System.Serializable]
    public class DamageTileEffect : OneShotStatusEffect<Tile>
    {
        [SerializeField] private int _power;
        [SerializeField] private AttackStatType _type;
        [SerializeField] private Element _element;
        
        [SerializeReference] private List<DamagePowerBonus> _powerBonuses = new();
        
        private protected override void Execute()
        {
            var targets = new List<Unit>(Owner.Units);
            foreach (Unit target in targets)
            {
                int power = _power;
                foreach (DamagePowerBonus bonus in _powerBonuses)
                    power += bonus.GetBonus(target, Cause);

                target.TryTakeDamage(power, Cause, _type, _element, out _);
            }
        }
    }
    
    [System.Serializable]
    public abstract class DamagePowerBonus
    {
        public abstract int GetBonus(Unit target, CombatCause cause);
    }
}
