using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tile_Targeting_Strategies;
using AYellowpaper.SerializedCollections;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    [System.Serializable]
    public class ClassData
    {
        [field: Header("Display")]
        [field: SerializeField] public string DisplayName { get; private set; } = "Unnamed Class";
        
        [field: Header("Config")]
        [field: SerializeField] public AttackStatType BasicAttackStatType { get; private set; }
        [field: SerializeField] public Element BasicAttackElement { get; private set; }
        [field: SerializeReference] public TileTargetingStrategy BasicAttackTargetingStrategy { get; private set; } = new RangeTargetingStrategy();
        [field: SerializeField, Min(0)] public int OnBasicAttackEnergyRegen { get; private set; } = 1;
        
        [field: SerializeReference] public TileTargetingStrategy MoveTargetingStrategy { get; private set; } = new MovableRangeTargetingStrategy();
        [field: SerializeField, Min(1f)] public float DefendSpeedMultiplier { get; private set; } = 1.2f;
        [field: SerializeField, Min(0)] public int OnDefendHitEnergyRegen { get; private set; } = 1;
        
        [SerializeField, SerializedDictionary("Stat", "Tier",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Stat, Tier> _statProficiencies = new();
        public IReadOnlyDictionary<Stat, Tier> StatProficiencies => _statProficiencies;
        
        [SerializeField, SerializedDictionary("Stat", "Bonus",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Stat, int> _bonusStats = new();
        public IReadOnlyDictionary<Stat, int> BonusStats => _bonusStats;
        
        [field: SerializeField, Min(0)] public int BonusEnergy { get; private set; }
        
        [SerializeField, SerializedDictionary("Element", "Affinity",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Element, Affinity> _elementalAffinities = new();
        public IReadOnlyDictionary<Element, Affinity> ElementalAffinities => _elementalAffinities;

        [field: Header("Effects")]
        [field: SerializeField] public PassiveSO InnatePassive { get; private set; }
        [SerializeField] private List<PassiveSO> _passives = new();
        public IReadOnlyList<PassiveSO> Passives => _passives;
        [SerializeField] private List<AbilitySO> _abilities = new();
        public IReadOnlyList<AbilitySO> Abilities => _abilities;
    }
}
