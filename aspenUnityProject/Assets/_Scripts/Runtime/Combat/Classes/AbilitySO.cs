using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tile_Targeting_Strategies;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    [CreateAssetMenu(fileName = "New Ability", menuName = "Scriptable Objects/Combat/Ability")]
    public class AbilitySO : ScriptableObject
    {
        [field: Header("Display")]
        [field: SerializeField] public string DisplayName { get; private set; } = "New Ability";
        
        [field: Header("Cost")]
        [field: SerializeField, Min(0)] public int EnergyCost { get; private set; } = 1;
        [field: SerializeField, Min(0)] public int CapacityCost { get; private set; } = 1;

        [field: Header("Targeting")]
        [field: SerializeReference] public TileTargetingStrategy TargetingStrategy { get; private set; } = new RangeTargetingStrategy();
        
        [Header("Effects")]
        [SerializeField] private List<StatusEffectReference<Tile>> _tileEffects = new();
        public IEnumerable<StatusEffect<Tile>> TileEffects => _tileEffects.Select(reference => reference.Object);
        [SerializeField] private List<StatusEffectReference<Unit>> _selfUnitEffects = new();
        public IEnumerable<StatusEffect<Unit>> SelfUnitEffects => _selfUnitEffects.Select(reference => reference.Object);
    }
}