using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.UI;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _Scripts.Runtime.Combat.UI
{
    public class AbilitySelectUI : CombatPresenter
    {
        [SerializeField, Required] private Menu _menu;
        [SerializeField, Required] private Transform _abilityButtonsParent;
        [SerializeField, Required] private Button _buttonPrefab;
        private List<Button> _abilityButtons = new();

        public void PopulateCurrentAbilityButtons()
        {
            DestroyAbilityButtons();
            
            Unit currentUnit = _combatManager?.CurrentTurnUnit;
            if (currentUnit == null)
                return;

            foreach (Ability ability in currentUnit.Suit.EquippedAbilities)
            {
                ResolvedAbility resolvedAbility = ResolvedAbility.Resolve(currentUnit, ability);
                Button button = Instantiate(_buttonPrefab, _abilityButtonsParent);
                button.interactable = currentUnit.CanUseAbility(ability);
                _abilityButtons.Add(button);
                TMP_Text buttonText = button.GetComponentInChildren<TMP_Text>();

                string accuracy = resolvedAbility.UseAccuracy ? $"{resolvedAbility.Accuracy * 100f:0.##}%" : "N/A";
                buttonText.text = $"{ability.EnergyCost} - {ability.DisplayName} ({accuracy})";
                button.onClick.AddListener(() =>
                {
                    Menu.BackOrCloseIfCurrent(_menu);
                    _combatManagerBehavior.AbilitySelectionState.SelectAbility(ability);
                    _combatManagerBehavior.StateMachine.ChangeState(_combatManagerBehavior.AbilitySelectionState);
                });
            }
            
            Menu.ChangeCurrentSelectedObject(_abilityButtons[0]);
        }

        public void DestroyAbilityButtons()
        {
            foreach(Button button in _abilityButtons)
                Destroy(button.gameObject);
            _abilityButtons.Clear();
        }
    }
}
