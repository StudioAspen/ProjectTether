using System.Collections.Generic;
using AYellowpaper.SerializedCollections;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Global_Config
{
    [CreateAssetMenu(fileName = "Global Tier Multipliers", menuName = "Scriptable Objects/Combat/Global/Tier Multipliers")]
    public class GlobalTierMultipliersSO : ScriptableObject
    {
        [SerializeField, SerializedDictionary("Tier", "Multiplier",
             Order = SerializedDictionaryOrder.EnumDeclaration,
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Tier, float> _multipliers = new();
        public IReadOnlyDictionary<Tier, float> Multipliers => _multipliers;
    }
}