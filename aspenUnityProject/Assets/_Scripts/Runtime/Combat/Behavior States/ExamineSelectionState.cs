using System;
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
        public event Action<Tile> OnExamine = delegate { };
        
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
            
            GameManager.Instance.OnGameStateChanged -= GameManager_OnGameStateChanged;
        }

        private void GameManager_OnGameStateChanged(GameManager.State newState)
        {
            if (newState != GameManager.State.Combat)
                return;

            SetExamineState(IsExamining);
        }

        public void EndExamine()
        {
            if (!IsExamining)
                return;

            SetExamineState(false);
        }

        private void SetExamineState(bool isExamining)
        {
            IsExamining = isExamining;

            if (InputManager.Instance != null)
            {
                if (isExamining)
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
        }
        
        private protected override void OnConfirm(InputAction.CallbackContext context)
        {
            if (IsExamining)
                return;
            
            SetExamineState(true);
            OnExamine?.Invoke(_context.CombatManager.CurrentTurnUnit.Tile);
        }

        private protected override CombatAction CreateOnConfirmAction(Unit unit, Tile target)
        {
            return new NoneAction(_context.CombatManager, unit);
        }

        private protected override bool IsValidTileOption(Tile tile)
        {
            return true;
        }
        
        private protected override bool IsTileSelectable(Tile neighborTile)
        {
            return CreateOnConfirmAction(_context.CombatManager.CurrentTurnUnit, neighborTile).CanStart();
        }
    }
}
