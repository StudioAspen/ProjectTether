using System.Collections.Generic;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Global_Config
{
    [CreateAssetMenu(fileName = "Global Unit Turn Priority", menuName = "Scriptable Objects/Combat/Global/Unit Turn Priority")]
    public class GlobalUnitTurnPrioritySO : ScriptableObject
    {
        [InfoBox("Higher priority units are at the top, lower are at the bottom. Units not specified here will default to an unpredictable order.")]
        [SerializeField] private List<UnitDataSO> _allyUnitPriorities = new();
        public List<UnitDataSO> AllyUnitPriorities => _allyUnitPriorities;
        
        [Space]
        [SerializeField] private List<UnitDataSO> _enemyUnitPriorities = new();
        public List<UnitDataSO> EnemyUnitPriorities => _enemyUnitPriorities;
    }
}