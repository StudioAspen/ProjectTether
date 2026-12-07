using System.Collections.Generic;
using AYellowpaper.SerializedCollections;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Global_Config
{
    [CreateAssetMenu(fileName = "Global Affinity Multipliers", menuName = "Scriptable Objects/Combat/Global/Affinity Multipliers")]
    public class GlobalAffinityMultipliersSO : ScriptableObject
    {
        [SerializeField, SerializedDictionary("Affinity", "Multiplier",
             Order = SerializedDictionaryOrder.EnumDeclaration,
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Affinity, float> _multipliers = new();
        public IReadOnlyDictionary<Affinity, float> Multipliers => _multipliers;
    }
}