using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Managers;
using _Scripts.Runtime.State_Machine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class AttackSelectionState : State<CombatManagerBehavior>
    {
        private TileBehavior _currentTile;
        
        public AttackSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        public override void Enter()
        {
            _currentTile = _context.TileBehaviors[_context.CombatManager.CurrentTurnUnit.Tile];
            
            _currentTile.Highlight(true, Color.blue);
            
            // Highlight neighbors
            List<Vector3Int> neighborCoordinates =
                CubeTileCoordinates.GetNeighboringCoordinates(_context.CombatManager.CurrentTurnUnit.Tile.CubeCoordinates);
            List<Vector3Int> validNeighborCoordinates = GetValidNeighborCoordinates(neighborCoordinates);
            foreach (Vector3Int neighborCoordinate in neighborCoordinates)
            {
                Tile tile = _context.CombatManager.Tiles[neighborCoordinate];
                TileBehavior tileBehavior = _context.TileBehaviors[tile];
                tileBehavior.Highlight(true, validNeighborCoordinates.Contains(neighborCoordinate) ? Color.green : Color.red);
            }
            
            InputManager.Instance.Actions.TileSelect.Move.performed += OnMove;
            InputManager.Instance.Actions.TileSelect.Confirm.performed += OnConfirm;
            InputManager.Instance.Actions.TileSelect.Cancel.performed += OnCancel;
        }

        public override void Exit()
        {
            foreach (TileBehavior tileBehavior in _context.TileBehaviors.Values)
                tileBehavior.Highlight(false);
            
            if (InputManager.Instance != null)
            {
                InputManager.Instance.Actions.TileSelect.Move.performed -= OnMove;
                InputManager.Instance.Actions.TileSelect.Confirm.performed -= OnConfirm;
                InputManager.Instance.Actions.TileSelect.Cancel.performed -= OnCancel;
            }
        }

        public override void Update()
        {
            
        }
        
        private void OnMove(InputAction.CallbackContext context)
        {
            Vector2 moveInput = context.ReadValue<Vector2>();
            
            List<Vector3Int> neighborCoordinates =
                CubeTileCoordinates.GetNeighboringCoordinates(_context.CombatManager.CurrentTurnUnit.Tile.CubeCoordinates);
            List<Vector3Int> validNeighborCoordinates = GetValidNeighborCoordinates(neighborCoordinates);
            if (!CubeTileCoordinates.TryGetClosestCubeCoordinate(moveInput, _currentTile.Tile.CubeCoordinates,
                    validNeighborCoordinates, out Vector3Int closestCoordinate))
                return;
            Tile targetTile = _context.CombatManager.Tiles[closestCoordinate];
           
            _currentTile.Highlight(true, validNeighborCoordinates.Contains(_currentTile.Tile.CubeCoordinates) ? Color.green : Color.red);
            _currentTile = _context.TileBehaviors[targetTile];
            _currentTile.Highlight(true, Color.blue);
        }
        
        private void OnConfirm(InputAction.CallbackContext context)
        {
            if (_context.CombatManager.CurrentTurnUnit.Tile == _currentTile.Tile)
                return;
            
            _context.CombatManager.StartAction(new BasicAttackAction(_context.CombatManager, _context.CombatManager.CurrentTurnUnit, _currentTile.Tile));
            _stateMachine.ChangeState(_context.ObserveState);
        }

        private void OnCancel(InputAction.CallbackContext context)
        {
            _stateMachine.ChangeState(_context.ActionSelectionState);
        }

        private List<Vector3Int> GetValidNeighborCoordinates(List<Vector3Int> neighborCoordinates)
        {
            List<Vector3Int> validNeighborCoordinates = new();
            foreach (Vector3Int neighborCoordinate in neighborCoordinates)
            {
                if (!_context.CombatManager.Tiles.TryGetValue(neighborCoordinate, out Tile neighborTile))
                    continue;

                if (!neighborTile.CanBeAttackedByFaction(_context.CombatManager.CurrentTurnUnit.Data.Faction))
                    continue;
                
                validNeighborCoordinates.Add(neighborCoordinate);
            }
            
            return validNeighborCoordinates;
        }
    }
}