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
    public class AttackSelectionState : TileSelectionState
    {
        public AttackSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        private protected override CombatAction CreateOnConfirmAction(Unit unit, Tile target)
        {
            return new BasicAttackAction(_context.CombatManager, _context.CombatManager.CurrentTurnUnit,
                _currentTile.Tile);
        }

        private protected override bool IsValidNeighbor(Tile neighborTile)
        {
            if (!neighborTile.CanBeAttackedByFaction(_context.CombatManager.CurrentTurnUnit.Data.Faction))
                return false;

            return true;
        }
    }
}