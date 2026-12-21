using System.Collections.Generic;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [System.Serializable]
    public class DamageTileEffect : UnitTargetedTileEffect
    {
        [SerializeField] private int _power;
        [SerializeField] private AttackStatType _type;
        [SerializeField] private Element _element;
        
        [SerializeReference] private List<DamagePowerBonus> _powerBonuses = new();
        
        private protected override void ExecuteOnUnit(Unit target)
        {
            int power = _power;
            foreach (DamagePowerBonus bonus in _powerBonuses)
                power += bonus.GetBonus(target, Cause);

            target.TryTakeDamage(power, _type, _element, Cause, out _);
        }
    }
    
    [System.Serializable]
    public abstract class DamagePowerBonus
    {
        public abstract int GetBonus(Unit target, CombatCause cause);
    }
}
