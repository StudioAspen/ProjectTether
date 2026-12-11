using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

namespace _Scripts.Runtime.Combat.UI
{
    public class UnitInfoUI : MonoBehaviour
    {
        private Unit _unit;

        [SerializeField, Required] private TMP_Text _debugText;
        
        public void SetData(Unit unit)
        {
            _unit = unit;

            _debugText.text = $"Name: {_unit.Data.DisplayName}\n" +
                              $"HP: {_unit.Health.CurrentValue}/{_unit.Health.MaxValue.GetIntValue()}\n" +
                              $"Energy: {_unit.Suit.CurrentEnergy}/{_unit.Suit.MaxEnergy.GetIntValue()}\n" +
                              $"Defending: {_unit.IsDefending}\n" +
                              $"Stunned: {_unit.IsStunned}\n" +
                              $"Basic Attack: {_unit.Suit.EquippedClassData.BasicAttackStatType}, {_unit.Suit.EquippedClassData.BasicAttackElement}, {_unit.Suit.EquippedClassData.BasicAttackTargetingStrategy.GetType().Name}\n" +
                              $"Move: {_unit.Suit.EquippedClassData.MoveTargetingStrategy.GetType().Name}\n";

            _debugText.text += "Stats:\n";
            foreach (Stat stat in _unit.Stats.Keys)
                _debugText.text += $"{stat} = {_unit.Stats[stat].GetIntValue()}\n";

            _debugText.text += $"Turns until: {(_unit.CombatManager.CurrentTurnUnit == _unit ? "Current" : _unit.CombatManager.TurnQueue.GetTurnsUntilUnit(_unit))}\n";
        }
    }
}
