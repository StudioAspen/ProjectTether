using _Scripts.Runtime.Combat.Combat_States;
using System;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Behavior_States;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.UI;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

namespace _Scripts.Runtime.Combat.UI
{
    public class ActionWheelUI : CombatPresenter
    {
        private bool _canAct => _combatManager?.CurrentTurnUnit != null && !_combatManager.CurrentTurnUnit.IsStunned;
        private bool _canMove => _canAct && _combatManager.CurrentTurnUnit.CanMove;
        private bool _canDefend => _canAct && _combatManager.CurrentTurnUnit.Suit.CanUseAbility(
            _combatManager.CurrentTurnUnit.Suit.EquippedClassData.DefendAbility.Object);

        [SerializeField, Required] private Menu _menu;
        [SerializeField, Required] private Button _moveButton;
        [SerializeField, Required] private Button _attackButton;
        [SerializeField, Required] private Button _defendButton;
        [SerializeField, Required] private Button _examineButton;
        [SerializeField, Required] private Button _abilityButton;
        [SerializeField, Required] private Button _passButton;

        private void Update()
        {
            if (_combatManager != null && _combatManagerBehavior.StateMachine?.CurrentState is ActionSelectionState)
                UpdateButtonStates();
        }

        private protected override void SubscribeToEvents()
        {
            _combatManagerBehavior.StateMachine.OnStateChanged += CombatManagerBehavior_OnStateChanged;
            CombatManagerBehavior_OnStateChanged(_combatManagerBehavior.StateMachine.CurrentState);
        }

        private protected override void UnsubscribeToEvents()
        {
            _combatManagerBehavior.StateMachine.OnStateChanged -= CombatManagerBehavior_OnStateChanged;
        }

        private void CombatManagerBehavior_OnStateChanged(State<CombatManagerBehavior> newState)
        {
            if (newState is ActionSelectionState)
            {
                UpdateButtonStates();
                Menu.Focus(_menu);
            }
            else
            {
                _menu.BackOrClose();
            }
        }

        private void UpdateButtonStates()
        {
            _moveButton.interactable = _canMove;
            _attackButton.interactable = _canAct;
            _defendButton.interactable = _canDefend;
            _examineButton.interactable = _canAct;
            _abilityButton.interactable = _canAct && _combatManager.CurrentTurnUnit.Suit.EquippedAbilities.Count > 0;
            _passButton.interactable = true;
        }

        public void OnMovePressed()
        {
            if (!_canMove)
                return;

            _combatManagerBehavior.StateMachine.ChangeState(_combatManagerBehavior.MoveSelectionState);
        }

        public void OnAttackPressed()
        {
            if (!_canAct)
                return;

            _combatManagerBehavior.AbilitySelectionState.SelectAbility(_combatManager.CurrentTurnUnit.Suit.EquippedClassData.BasicAttackAbility.Object);
            _combatManagerBehavior.StateMachine.ChangeState(_combatManagerBehavior.AbilitySelectionState);
        }

        public void OnDefendPressed()
        {
            if (!_canDefend)
                return;

            _combatManagerBehavior.AbilitySelectionState.SelectAbility(_combatManager.CurrentTurnUnit.Suit.EquippedClassData.DefendAbility.Object);
            _combatManagerBehavior.StateMachine.ChangeState(_combatManagerBehavior.AbilitySelectionState);
        }

        public void OnExaminePressed()
        {
            _combatManagerBehavior.StateMachine.ChangeState(_combatManagerBehavior.ExamineSelectionState);
        }
        
        public void OnPassPressed()
        {
            if (_combatManager.StateMachine.CurrentState is PickActionState actions)
                actions.Pass();
        }
    }
}
