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
        public ExamineSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        private protected override void OnConfirm(InputAction.CallbackContext context)
        {
            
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
