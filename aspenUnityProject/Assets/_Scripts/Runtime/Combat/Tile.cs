using System.Collections.Generic;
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
    }
}