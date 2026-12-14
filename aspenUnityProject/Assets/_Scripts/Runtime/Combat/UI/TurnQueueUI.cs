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

            var shownStuns = new HashSet<Unit>();
            Unit currentUnit = _combatManager.CurrentTurnUnit;
            _queueText.text = $"Current: {GetUnitLabel(currentUnit, shownStuns)}\n";
            _queueText.text += "Queue:\n";

            List<Unit> unitQueue = new(_combatManager.TurnQueue.UnitQueue);
            for (int i = 0; i < Mathf.Min(_combatManagerBehavior.GlobalConfig.PredictedTurnsPerUnit, unitQueue.Count); i++)
            {
                Unit unit = unitQueue[i];
                _queueText.text += GetUnitLabel(unit, shownStuns);
                if (i != unitQueue.Count - 1)
                    _queueText.text += "\n";
            }
        }

        private static string GetUnitLabel(Unit unit, HashSet<Unit> shownStuns)
        {
            if (unit == null)
                return "None";

            bool showStunned = unit.IsStunned && shownStuns.Add(unit);
            return $"{unit.Data.DisplayName}{(showStunned ? " [STUNNED]" : string.Empty)}";
        }
    }
}
