using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tile_Targeting_Strategies;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    [System.Serializable]
    public class Ability
    {
        [field: SerializeField, FoldoutGroup("Display")] public string DisplayName { get; private set; } = "New Ability";
        
        [field: SerializeField, Min(0), FoldoutGroup("Cost")] public int EnergyCost { get; private set; } = 1;
        [field: SerializeField, Min(0), FoldoutGroup("Cost")] public int CapacityCost { get; private set; } = 1;
        
        [field: SerializeReference, FoldoutGroup("Targeting")] public TileTargetingStrategy TargetingStrategy { get; private set; } = new RangeTargetingStrategy();
        
        [SerializeField, FoldoutGroup("Effects")] private List<StatusEffectReference<Tile>> _tileEffects = new();
        public IEnumerable<StatusEffect<Tile>> TileEffects => _tileEffects.Select(reference => reference.Object);
        [SerializeField, FoldoutGroup("Effects")] private List<StatusEffectReference<Unit>> _selfUnitEffects = new();
        public IEnumerable<StatusEffect<Unit>> SelfUnitEffects => _selfUnitEffects.Select(reference => reference.Object);
    }
}