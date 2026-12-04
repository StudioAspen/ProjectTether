using System.Collections.Generic;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Combat.Status_Effects;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public class Tile : IStatusEffectOwner<Tile>, IStatusEffectSource
    {
        public readonly CombatManager CombatManager;
        public readonly Vector3Int CubeCoordinates;
        
        private List<Unit> _units = new();
        public IReadOnlyList<Unit> Units => _units;
        
        public Faction CurrentFaction { get; private set; }
        
        public StatusEffectContainer<Tile> StatusEffects { get; private set; }

        public Tile(CombatManager combatManager, Vector3Int cubeCoordinates)
        {
            CombatManager = combatManager;
            CubeCoordinates = cubeCoordinates;
            
            StatusEffects = new StatusEffectContainer<Tile>(this);
        }

        public bool TryAddUnit(Unit unit)
        {
            if (CurrentFaction != Faction.Neutral && CurrentFaction != unit.Data.Faction)
                return false;
            
            if (_units.Count >= EncounterDataSO.TileMaxUnits)
                return false;

            _units.Add(unit);
            CurrentFaction = unit.Data.Faction;
            return true;
        }

        public void RemoveUnit(Unit unit)
        {
            _units.Remove(unit);
            
            if(_units.Count == 0)
                CurrentFaction = Faction.Neutral;
        }
        
        public void MoveUnit(Unit unit, Tile targetTile)
        {
            if (!targetTile.TryAddUnit(unit))
                return;
            
            RemoveUnit(unit);
        }
    }
}