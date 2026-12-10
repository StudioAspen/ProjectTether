using System.Collections.Generic;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    [CreateAssetMenu(fileName = "New Passive", menuName = "Scriptable Objects/Combat/Passive")]
    public class PassiveSO : ScriptableObject
    {
        [field: Header("Display")]
        [field: SerializeField] public string DisplayName { get; private set; } = "New Passive";
        
        [field: Header("Cost")]
        [field: SerializeField, Min(0)] public int CapacityCost { get; private set; } = 1;
        
        [Header("Effects")]
        [SerializeField] private List<StatusEffectSO<Unit>> _selfUnitEffects = new();
        public IReadOnlyList<StatusEffectSO<Unit>> SelfUnitEffects => _selfUnitEffects;
    }
}