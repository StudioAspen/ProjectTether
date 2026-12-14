using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using AYellowpaper.SerializedCollections;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Units
{
    [CreateAssetMenu(fileName = "New Unit", menuName = "Scriptable Objects/Combat/Unit")]
    public class UnitDataSO : ScriptableObject
    {
        [field: Header("Display")]
        [field: SerializeField] public string DisplayName { get; private set; } = "Unnamed Unit";
        
        [field: SerializeField, TextArea(3, 10)] public string Description { get; private set; } = "Placeholder description";
        
        [field: SerializeField] public Sprite DisplayPortrait { get; private set; }
        
        [field: SerializeField] public UnitBehavior Prefab { get; private set; }
        
        [field: Header("Data")]
        [field: SerializeField] public bool IsPlayerControlled { get; private set; } = false;
        [field: SerializeField] public Faction Faction { get; private set; } = Faction.Neutral;
        
        [SerializeField, SerializedDictionary("Stat", "Base Value",
            Order = SerializedDictionaryOrder.EnumDeclaration,
            AllowAdd = false, 
            AllowRemove = false, 
            AutoPopulateEnum = true,
            ReadOnlyKeys = true
            )]
        private SerializedDictionary<Stat, int> _baseStats = new();
        public IReadOnlyDictionary<Stat, int> BaseStats => _baseStats;
        
        [field: SerializeField] public ClassDataReference DefaultClassData { get; private set; }
    }
}
