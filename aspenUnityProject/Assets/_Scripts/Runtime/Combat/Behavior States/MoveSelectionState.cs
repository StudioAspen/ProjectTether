using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Managers;
using _Scripts.Runtime.State_Machine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class MoveSelectionState : TileSelectionState
    {
        public MoveSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        private protected override CombatAction CreateOnConfirmAction(Unit unit, Tile target)
        {
            return new MoveAction(_context.CombatManager, unit, target);
        }

        private protected override bool IsValidNeighbor(Tile neighborTile)
        {
            return CreateOnConfirmAction(_context.CombatManager.CurrentTurnUnit, neighborTile).CanStart();
        }
    }
}
