using System.Collections.Generic;
using AYellowpaper.SerializedCollections;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    [System.Serializable]
    public class ClassData
    {
        [field: SerializeField] public AttackStatType BasicAttackStatType { get; private set; }
        [field: SerializeField] public Element BasicAttackElement { get; private set; }
        [field: SerializeField, Min(1)] public int MoveRange { get; private set; } = 1;
        [field: SerializeField, Min(1)] public int AttackRange { get; private set; } = 1;
        [field: SerializeField, Min(1f)] public float DefendSpeedMultiplier { get; private set; } = 1.2f;
        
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
        
        [SerializeField, SerializedDictionary("Element", "Affinity",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Element, Affinity> _elementalAffinities = new();
        public IReadOnlyDictionary<Element, Affinity> ElementalAffinities => _elementalAffinities;
    }
}