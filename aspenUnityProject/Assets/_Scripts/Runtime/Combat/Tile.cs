using System.Collections.Generic;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Combat.Status_Effects;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public class Tile : IStatusEffectOwner<Tile>, IStatusEffectSource
    {
        public readonly Vector3Int CubeCoordinates;
        
        private List<Unit> _units;
        public IReadOnlyList<Unit> Units => _units;
        
        public Faction CurrentFaction { get; private set; }
        
        public StatusEffectContainer<Tile> StatusEffects { get; private set; }

        public Tile(Vector3Int cubeCoordinates, List<Unit> units)
        {
            CubeCoordinates = cubeCoordinates;
            
            _units = units;
            
            // Assume faction of the first unit
            CurrentFaction = Faction.Neutral;
            if (_units.Count > 0)
                CurrentFaction = _units[0].Data.Faction;
            
            StatusEffects = new StatusEffectContainer<Tile>(this);
        }

        public bool TryAddUnit(Unit unit)
        {
            if (_units.Count >= EncounterDataSO.TileMaxUnits)
                return false;

            _units.Add(unit);
            return true;
        }

        public void RemoveUnit(Unit unit)
        {
            _units.Remove(unit);
        }
        
        public void MoveUnit(Unit unit, Tile targetTile)
        {
            if (!targetTile.TryAddUnit(unit))
                return;
            
            RemoveUnit(unit);
        }
    }
}