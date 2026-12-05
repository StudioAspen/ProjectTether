using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Persistent_Data;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public class CombatManagerBehavior : MonoBehaviour
    {
        public CombatManager CombatManager { get; private set; }
        
        [SerializeField, Required] private GlobalUnitTurnPrioritySO _globalUnitTurnPriority;
        [SerializeField, Required] private EncounterDataSO _fallbackEncounterData;
        
        [field: SerializeField, Min(5), InfoBox("Must be greater than the intended display queue size")] 
        public int PredictedTurnsPerUnit { get; private set; } = 10;
        
        [Header("Debug")]
        [ShowInInspector] private List<UnitDataSO> _debugQueue => CombatManager?.TurnOrderQueue.UnitQueue.Take(PredictedTurnsPerUnit).Select(unit => unit.Data).ToList();

        private void Awake()
        {
            EncounterDataSO currentEncounterData = GameSession.Instance.CurrentEncounterData;
            if (currentEncounterData == null)
            {
                Debug.LogWarning($"No current EncounterData in GameSession, falling back to {_fallbackEncounterData.name} data.");
                currentEncounterData = _fallbackEncounterData;
            }

            if (currentEncounterData == null)
            {
                Debug.LogWarning($"No current EncounterData in GameSession AND no fallback EncounterData. CombatManager will not be initialized");
                return;
            }
            
            CombatManager = new CombatManager(currentEncounterData, _globalUnitTurnPriority, PredictedTurnsPerUnit);
        }

        private void OnDestroy()
        {
            CombatManager?.Dispose();
        }

        [Button("Start Battle")]
        public void StartBattle()
        {
            CombatManager?.StartBattle();
        }
    }
}
