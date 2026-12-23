using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.UI;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _Scripts.Runtime.Combat.UI
{
    public class UnitInfoUI : MonoBehaviour
    {
        private Unit _unit;

        [SerializeField, Required] private TMP_Text _debugText;
        [SerializeField, Required] private Transform _statusEffectGrid;
        [SerializeField, Required] private UnitStatusEffectUI _statusEffectUIPrefab;

        private readonly List<UnitStatusEffectUI> _spawnedStatusEffectUIs = new();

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
            
            RebuildStatusEffects();
        }

        private void RebuildStatusEffects()
        {
            _spawnedStatusEffectUIs.Clear();
            foreach (Transform child in _statusEffectGrid)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            foreach (StatusEffect<Unit> statusEffect in _unit.StatusEffects.Effects)
            {
                var spawnedStatusEffectUI = Instantiate(_statusEffectUIPrefab, _statusEffectGrid);
                spawnedStatusEffectUI.Init(statusEffect);
                _spawnedStatusEffectUIs.Add(spawnedStatusEffectUI);
            }
        }

        public void SelectFirstStatusEffect()
        {
            Selectable first = null;
            if (_spawnedStatusEffectUIs.Count > 0)
                first = _spawnedStatusEffectUIs[0].GetComponent<Selectable>();

            Menu.ChangeCurrentSelectedObject(first);
        }
    }
}
