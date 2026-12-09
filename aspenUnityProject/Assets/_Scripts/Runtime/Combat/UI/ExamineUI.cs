using System;
using _Scripts.Runtime.Combat.Behavior_States;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Managers;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.UI;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Scripts.Runtime.Combat.UI
{
    public class ExamineUI : CombatUI
    {
        [SerializeField, Required] private Menu _tileInfoMenu;
        [SerializeField, Required] private TileInfoUI _tileInfoUI;

        private void LateUpdate()
        {
            if (_combatManagerBehavior != null)
                _tileInfoUI.DebugText.fontStyle = _combatManagerBehavior.ExamineSelectionState.IsExamining ? FontStyles.Bold : FontStyles.Normal;
        }

        private protected override void SubscribeToEvents()
        {
            _combatManagerBehavior.StateMachine.OnStateChanged += CombatManagerBehavior_OnStateChanged;
            CombatManagerBehavior_OnStateChanged(_combatManagerBehavior.StateMachine.CurrentState);

            _combatManagerBehavior.ExamineSelectionState.OnTileSelected += OnTileSelected;
            _combatManagerBehavior.ExamineSelectionState.OnExamine += OnExamine;

            InputManager.Instance.Actions.UI.Back.performed += Input_OnBack;
        }

        private protected override void UnsubscribeToEvents()
        {
            _combatManagerBehavior.StateMachine.OnStateChanged += CombatManagerBehavior_OnStateChanged;
            
            _combatManagerBehavior.ExamineSelectionState.OnTileSelected -= OnTileSelected;
            _combatManagerBehavior.ExamineSelectionState.OnExamine -= OnExamine;
            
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
        
        private void OnExamine(Tile tile)
        {
            _tileInfoMenu.SetInteractable(true);
            Menu.Focus(_tileInfoMenu);
        }
        
        private void Input_OnBack(InputAction.CallbackContext context)
        {
            if(Menu.CurrentActiveMenu == _tileInfoMenu)
                EndExamine();
        }

        private void EndExamine()
        {
            _tileInfoMenu.SetInteractable(false);
            _combatManagerBehavior.ExamineSelectionState.EndExamine();
        }
    }
}