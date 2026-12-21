using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Status_Effects.Unit_Effects;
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

            Ability basicAttack = _unit.Suit.EquippedClassData.BasicAttackAbility.Object;
            _debugText.text = $"Name: {_unit.Data.DisplayName}\n" +
                              $"HP: {_unit.Health.CurrentValue}/{_unit.Health.MaxValue}\n" +
                              $"Energy: {_unit.CurrentEnergy}/{_unit.MaxEnergy}\n" +
                              $"Defending: {_unit.IsDefending}\n" +
                              $"Stunned: {_unit.IsStunned}\n" +
                              $"Basic Attack: {basicAttack.DisplayName}\n" +
                              $"Move: {_unit.Suit.EquippedClassData.MoveTargetingStrategy.GetType().Name}\n";

            _debugText.text += "Stats:\n";
            foreach (Stat stat in _unit.Stats.Keys)
            {
                string statName = stat == Stat.HP ? "Health" : stat.ToString();
                float statValue = stat == Stat.HP || stat == Stat.Energy
                    ? _unit.Stats[stat].GetFloatValue()
                    : _unit.Stats[stat].GetIntValue();
                _debugText.text += $"{statName} = {statValue:0.##}\n";
            }

            _debugText.text += $"Dodge Chance = {Mathf.Clamp01(_unit.DodgeChance.GetFloatValue()) * 100f:0.##}%\n";

            _debugText.text += $"Turns until: {(_unit.CombatManager.CurrentTurnUnit == _unit ? "Current" : _unit.CombatManager.TurnQueue.GetTurnsUntilUnit(_unit))}\n";

            _debugText.text += "Status Effects:\n";
            if (_unit.StatusEffects.Effects.Count == 0)
                _debugText.text += "None";
            else
            {
                for (int i = 0; i < _unit.StatusEffects.Effects.Count; i++)
                {
                    StatusEffect<Unit> statusEffect = _unit.StatusEffects.Effects[i];
                    _debugText.text += statusEffect.DisplayName;
                    if (statusEffect.ShowStacks)
                        _debugText.text += $" x{statusEffect.StackCount}";
                    if (statusEffect is TurnDurationStatusEffect turnEffect && !turnEffect.IsInfinite)
                        _debugText.text += $" ({turnEffect.RemainingTurns} {(turnEffect.RemainingTurns == 1 ? "turn" : "turns")})";
                    if (i != _unit.StatusEffects.Effects.Count - 1)
                        _debugText.text += ", ";
                }
            }
        }
    }
}
