using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Managers;
using _Scripts.Runtime.State_Machine;
using UnityEngine.InputSystem;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class ExamineSelectionState : TileSelectionState
    {
        public bool IsExamining { get; private set; }
        public event Action<bool, Tile> OnExamineStateChanged = delegate { };
        
        public ExamineSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        public override void Enter()
        {
            base.Enter();
            
            SetExamineState(false);
            
            GameManager.Instance.OnGameStateChanged += GameManager_OnGameStateChanged;
        }

        public override void Exit()
        {
            base.Exit();
            
            SetExamineState(false);

            // Tile selection disables UI input, restore it when leaving Examine
            if (InputManager.Instance != null)
                InputManager.Instance.Actions.UI.Enable();
            
            if(GameManager.Instance != null)
                GameManager.Instance.OnGameStateChanged -= GameManager_OnGameStateChanged;
        }

        private void SetExamineState(bool isExamining)
        {
            IsExamining = isExamining;
            OnExamineStateChanged?.Invoke(isExamining, SelectedTile);
            
            UpdateActiveInputs();
        }

        public void CancelExamine()
        {
            if (!IsExamining)
                return;
            
            SetExamineState(false);
        }

        private void UpdateActiveInputs()
        {
            if (InputManager.Instance == null)
                return;
            
            if (IsExamining)
            {
                InputManager.Instance.Actions.UI.Enable();
                InputManager.Instance.Actions.TileSelect.Disable();
            }
            else
            {
                InputManager.Instance.Actions.UI.Disable();
                InputManager.Instance.Actions.TileSelect.Enable();
            }
        }
        
        private void GameManager_OnGameStateChanged(GameManager.State newState)
        {
            if (newState != GameManager.State.Combat)
                return;

            // Unpause enables some of the inputs we don't want
            UpdateActiveInputs(); 
        }
        
        private protected override void OnConfirm(InputAction.CallbackContext context)
        {
            if (IsExamining)
                return;
            
            SetExamineState(true);
        }

        private protected override CombatAction CreateOnConfirmAction(Unit unit, Tile target)
        {
            return null;
        }

        private protected override IEnumerable<Tile> GetCandidateTiles()
        {
            return _context.CombatManager.Tiles.Values;
        }
        
        private protected override bool IsTileSelectable(Tile neighborTile)
        {
            return true;
        }
    }
}
