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
            return new BasicAttackAction(_context.CombatManager, unit, target);
        }

        private protected override bool IsValidTileOption(Tile tile)
        {
            Tile currentTile = _context.CombatManager.CurrentTurnUnit.Tile;
            List<Vector3Int> neighborTileCoordinates =
                CubeTileCoordinates.GetNeighboringCoordinates(currentTile.CubeCoordinates);

            return neighborTileCoordinates.Contains(tile.CubeCoordinates);
        }
        
        private protected override bool IsTileSelectable(Tile tile)
        {
            return CreateOnConfirmAction(_context.CombatManager.CurrentTurnUnit, tile).CanStart();
        }
    }
}
