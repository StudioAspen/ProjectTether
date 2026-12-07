using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Units;
using TMPro;
using UnityEngine;

namespace _Scripts.Runtime.Combat.UI
{
    public class TurnQueueUI : MonoBehaviour
    {
        private CombatManagerBehavior _combatManagerBehavior;
        
        [SerializeField] private TMP_Text _queueText;

        private void Awake()
        {
            _combatManagerBehavior = FindAnyObjectByType<CombatManagerBehavior>();
        }

        private void LateUpdate()
        {
            CombatManager combatManager = _combatManagerBehavior?.CombatManager;
            if (combatManager == null)
            {
                _queueText.text = "No combat manager found";
                return;
            }

            Unit currentUnit = combatManager.CurrentTurnUnit;
            _queueText.text = $"Current: {(currentUnit != null ? $"{currentUnit.Data.DisplayName}" : "None")}\n";
            _queueText.text += "Queue:\n";

            List<Unit> unitQueue = new(combatManager.TurnQueue.UnitQueue);
            for (int i = 0; i < Mathf.Min(_combatManagerBehavior.PredictedTurnsPerUnit, unitQueue.Count); i++)
            {
                Unit unit = unitQueue[i];
                _queueText.text += $"{unit.Data.DisplayName}";
                if (i != unitQueue.Count - 1)
                    _queueText.text += "\n";
            }
        }
    }
}