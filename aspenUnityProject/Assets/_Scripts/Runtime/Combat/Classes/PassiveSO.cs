using System.Collections.Generic;
using System.Linq;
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
        [SerializeField] private List<StatusEffectReference<Unit>> _selfUnitEffects = new();
        public IEnumerable<StatusEffect<Unit>> SelfUnitEffects => _selfUnitEffects.Select(reference => reference.Effect);
    }
}