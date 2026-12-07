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
            return new MoveAction(_context.CombatManager, _context.CombatManager.CurrentTurnUnit, _currentTile.Tile);
        }

        private protected override bool IsValidNeighbor(Tile neighborTile)
        {
            if (!neighborTile.CanAcceptUnit(_context.CombatManager.CurrentTurnUnit))
                return false;

            return true;
        }
    }
}