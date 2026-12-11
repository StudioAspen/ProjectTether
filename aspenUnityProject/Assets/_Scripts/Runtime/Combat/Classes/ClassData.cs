using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tile_Targeting_Strategies;
using AYellowpaper.SerializedCollections;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    [System.Serializable]
    public class ClassData
    {
        [field: BoxGroup("Display"), SerializeField] public string DisplayName { get; private set; } = "Unnamed Class";
        
        [field: BoxGroup("Basic Attack"), SerializeField] public AttackStatType BasicAttackStatType { get; private set; }
        [field: BoxGroup("Basic Attack"), SerializeField] public Element BasicAttackElement { get; private set; }
        [field: BoxGroup("Basic Attack"), SerializeReference] public TileTargetingStrategy BasicAttackTargetingStrategy { get; private set; } = new RangeTargetingStrategy();
        [field: BoxGroup("Basic Attack"), SerializeField, Min(0)] public int OnBasicAttackEnergyRegen { get; private set; } = 1;
        
        [field: BoxGroup("Movement"), SerializeReference] public TileTargetingStrategy MoveTargetingStrategy { get; private set; } = new MovableRangeTargetingStrategy();
        [field: BoxGroup("Defend"), SerializeField, Min(1f)] public float DefendSpeedMultiplier { get; private set; } = 1.2f;
        [field: BoxGroup("Defend"), SerializeField, Min(0)] public int OnDefendHitEnergyRegen { get; private set; } = 1;
        
        [BoxGroup("Stats"), SerializeField, SerializedDictionary("Stat", "Tier",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Stat, Tier> _statProficiencies = new();
        public IReadOnlyDictionary<Stat, Tier> StatProficiencies => _statProficiencies;
        
        [BoxGroup("Stats"), SerializeField, SerializedDictionary("Stat", "Bonus",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Stat, int> _bonusStats = new();
        public IReadOnlyDictionary<Stat, int> BonusStats => _bonusStats;
        
        [field: BoxGroup("Stats"), SerializeField, Min(0)] public int BonusEnergy { get; private set; }
        
        [BoxGroup("Elemental Affinities"), SerializeField, SerializedDictionary("Element", "Affinity",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Element, Affinity> _elementalAffinities = new();
        public IReadOnlyDictionary<Element, Affinity> ElementalAffinities => _elementalAffinities;

        [field: BoxGroup("Effects"), SerializeField] public PassiveSO InnatePassive { get; private set; }
        [BoxGroup("Effects"), SerializeField] private List<PassiveSO> _passives = new();
        public IReadOnlyList<PassiveSO> Passives => _passives;
        [BoxGroup("Effects"), SerializeField] private List<AbilitySO> _abilities = new();
        public IReadOnlyList<AbilitySO> Abilities => _abilities;
    }
}
