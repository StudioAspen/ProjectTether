using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    [CreateAssetMenu(fileName = "New Passive", menuName = "Scriptable Objects/Combat/Passive")]
    public class PassiveSO : ScriptableObject
    {
        [field: SerializeField, FoldoutGroup("Display")] public string DisplayName { get; private set; } = "New Passive";
        
        [field: SerializeField, Min(0), FoldoutGroup("Cost")] public int CapacityCost { get; private set; } = 1;
        
        [SerializeField, FoldoutGroup("Effects")] private List<StatusEffectReference<Unit>> _selfUnitEffects = new();
        public IEnumerable<StatusEffect<Unit>> SelfUnitEffects => _selfUnitEffects.Select(reference => reference.Object);
    }
}