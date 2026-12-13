using System;
using _Scripts.Runtime.Combat.Behavior_States;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Managers;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.UI;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Scripts.Runtime.Combat.UI
{
    public class ExamineUI : CombatPresenter
    {
        [SerializeField, Required] private Menu _tileInfoMenu;
        [SerializeField, Required] private TileInfoUI _tileInfoUI;

        private protected override void SubscribeToEvents()
        {
            _combatManagerBehavior.StateMachine.OnStateChanged += CombatManagerBehavior_OnStateChanged;

            _combatManagerBehavior.ExamineSelectionState.OnTileSelected += OnTileSelected;
            _combatManagerBehavior.ExamineSelectionState.OnExamineStateChanged += OnExamineStateChanged;

            InputManager.Instance.Actions.UI.Back.performed += Input_OnBack;

            CombatManagerBehavior_OnStateChanged(_combatManagerBehavior.StateMachine.CurrentState);
        }

        private protected override void UnsubscribeToEvents()
        {
            _combatManagerBehavior.StateMachine.OnStateChanged -= CombatManagerBehavior_OnStateChanged;
            
            _combatManagerBehavior.ExamineSelectionState.OnTileSelected -= OnTileSelected;
            _combatManagerBehavior.ExamineSelectionState.OnExamineStateChanged -= OnExamineStateChanged;
            
            if(InputManager.Instance != null)
                InputManager.Instance.Actions.UI.Back.performed -= Input_OnBack;
        }

        private void CombatManagerBehavior_OnStateChanged(State<CombatManagerBehavior> newState)
        {
            if (newState is not ExamineSelectionState examineSelectionState)
            {
                _tileInfoMenu.gameObject.SetActive(false);
                Menu.BackOrCloseIfCurrent(_tileInfoMenu);
                return;
            }
            
            _tileInfoUI.SetData(examineSelectionState.SelectedTile);
            _tileInfoMenu.SetInteractable(false);
            _tileInfoMenu.gameObject.SetActive(true);
        }
        
        private void OnTileSelected(Tile tile)
        {
            _tileInfoUI.SetData(tile);
        }
        
        private void OnExamineStateChanged((bool isExamining, Tile selectedTile) examination)
        {
            if (examination.isExamining)
            {
                _tileInfoMenu.SetInteractable(true);
                Menu.Focus(_tileInfoMenu);
            }
            else
            {
                _tileInfoMenu.SetInteractable(false);
            }
        }
        
        private void Input_OnBack(InputAction.CallbackContext context)
        {
            if (!_tileInfoMenu.IsCurrentActiveMenu()) // Dont want backing out of unit info cancelling examine
                return;

            _combatManagerBehavior.ExamineSelectionState.CancelExamine();
        }
    }
}
