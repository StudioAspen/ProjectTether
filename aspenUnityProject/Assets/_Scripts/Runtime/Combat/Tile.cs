using System.Collections.Generic;
using _Scripts.Runtime.Combat.Status_Effects;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public class Tile : IStatusEffectOwner, IStatusEffectSource
    {
        public readonly Vector3Int Position;
        
        private List<Unit> _units;
        public IReadOnlyList<Unit> Units => _units;
        
        public StatusEffectContainer StatusEffects { get; private set; }

        public Tile(Vector3Int position, List<Unit> units)
        {
            Position = position;
            
            _units = units;
            StatusEffects = new StatusEffectContainer(this);
        }
    }
}