using System.Collections.Generic;
using _Scripts.Runtime.Combat.Units;
using TMPro;
using UnityEngine;

namespace _Scripts.Runtime.Combat.UI
{
    public class TurnQueueUI : CombatPresenter
    {
        [SerializeField] private TMP_Text _queueText;

        private void LateUpdate()
        {
            if (_combatManager == null)
            {
                _queueText.text = "No combat manager found";
                return;
            }

            Unit currentUnit = _combatManager.CurrentTurnUnit;
            _queueText.text = $"Current: {(currentUnit != null ? $"{currentUnit.Data.DisplayName}" : "None")}\n";
            _queueText.text += "Queue:\n";

            List<Unit> unitQueue = new(_combatManager.TurnQueue.UnitQueue);
            for (int i = 0; i < Mathf.Min(_combatManagerBehavior.GlobalConfig.PredictedTurnsPerUnit, unitQueue.Count); i++)
            {
                Unit unit = unitQueue[i];
                _queueText.text += $"{unit.Data.DisplayName}";
                if (i != unitQueue.Count - 1)
                    _queueText.text += "\n";
            }
        }
    }
}
