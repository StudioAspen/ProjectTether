using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tile_Targeting_Strategies;
using _Scripts.Runtime.Utilities;
using AYellowpaper.SerializedCollections;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    [System.Serializable]
    public class ClassData
    {
        [field: FoldoutGroup("Display"), SerializeField] public string DisplayName { get; private set; } = "Unnamed Class";
        
        [field: FoldoutGroup("Basic Attack"), SerializeField] public AttackStatType BasicAttackStatType { get; private set; }
        [field: FoldoutGroup("Basic Attack"), SerializeField] public Element BasicAttackElement { get; private set; }
        [field: FoldoutGroup("Basic Attack"), SerializeReference] public TileTargetingStrategy BasicAttackTargetingStrategy { get; private set; } = new RangeTargetingStrategy();
        [field: FoldoutGroup("Basic Attack"), SerializeField, Min(0)] public int OnBasicAttackEnergyRegen { get; private set; } = 1;
        
        [field: FoldoutGroup("Movement"), SerializeReference] public TileTargetingStrategy MoveTargetingStrategy { get; private set; } = new MovableRangeTargetingStrategy();
        [field: FoldoutGroup("Defend"), SerializeField, Min(1f)] public float DefendSpeedMultiplier { get; private set; } = 1.2f;
        [field: FoldoutGroup("Defend"), SerializeField, Min(0)] public int OnDefendHitEnergyRegen { get; private set; } = 1;
        
        [FoldoutGroup("Stats"), SerializeField, SerializedDictionary("Stat", "Tier",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Stat, Tier> _statProficiencies = new();
        public IReadOnlyDictionary<Stat, Tier> StatProficiencies => _statProficiencies;
        
        [FoldoutGroup("Stats"), SerializeField, SerializedDictionary("Stat", "Bonus",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Stat, int> _bonusStats = new();
        public IReadOnlyDictionary<Stat, int> BonusStats => _bonusStats;
        
        [field: FoldoutGroup("Stats"), SerializeField, Min(0)] public int BonusEnergy { get; private set; }
        
        [FoldoutGroup("Elemental Affinities"), SerializeField, SerializedDictionary("Element", "Affinity",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Element, Affinity> _elementalAffinities = new();
        public IReadOnlyDictionary<Element, Affinity> ElementalAffinities => _elementalAffinities;

        [field: FoldoutGroup("Effects"), SerializeField] public PassiveSO InnatePassive { get; private set; }
        [FoldoutGroup("Effects"), SerializeField] private List<PassiveSO> _passives = new();
        public IReadOnlyList<PassiveSO> Passives => _passives;
        [FoldoutGroup("Effects"), SerializeField] private List<Ability> _abilities = new();
        public IReadOnlyList<Ability> Abilities => _abilities;
    }
}
