using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Managers;
using _Scripts.Runtime.State_Machine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public abstract class TileSelectionState : State<CombatManagerBehavior>
    {
        private protected TileBehavior _selectedTile;

        public Tile SelectedTile => _selectedTile.Tile;
        public event Action<Tile> OnTileSelected = delegate { };
        
        protected TileSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }
        
        public override void Enter()
        {
            _selectedTile = _context.TileBehaviors[_context.CombatManager.CurrentTurnUnit.Tile];
            
            // Highlight valid tiles
            HashSet<Tile> validTiles = GetValidTiles();
            HashSet<Tile> selectableTiles = GetSelectableTiles(validTiles);
            foreach (Tile validTile in validTiles)
            {
                Color color = selectableTiles.Contains(validTile) ? _context.SelectableTileColor : _context.NotSelectableTileColor;
                
                TileBehavior tileBehavior = _context.TileBehaviors[validTile];
                tileBehavior.Highlight(true, color);
            }
            
            _selectedTile.Highlight(true, _context.SelectedTileColor);
            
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

            HashSet<Tile> validTiles = GetValidTiles();
            HashSet<Tile> selectableTiles = GetSelectableTiles(validTiles);
            if (!CubeTileCoordinates.TryGetClosestCubeCoordinate(moveInput, _selectedTile.Tile.CubeCoordinates,
                    selectableTiles.Select(tile => tile.CubeCoordinates).ToList(), out Vector3Int closestCoordinate))
                return;
            Tile targetTile = _context.CombatManager.Tiles[closestCoordinate];
            
            _selectedTile.Highlight(true, selectableTiles.Contains(_selectedTile.Tile) ? _context.SelectableTileColor : _context.NotSelectableTileColor);
            _selectedTile = _context.TileBehaviors[targetTile];
            _selectedTile.Highlight(true, _context.SelectedTileColor);
            
            OnTileSelected?.Invoke(targetTile);
        }
        
        private protected virtual void OnConfirm(InputAction.CallbackContext context)
        {
            CombatAction onConfirmAction =
                CreateOnConfirmAction(_context.CombatManager.CurrentTurnUnit, _selectedTile.Tile);
            if (!onConfirmAction.CanStart())
                return;

            _context.CombatManager.CombatActionRunner.StartAction(onConfirmAction);
            _stateMachine.ChangeState(_context.ObserveState);
        }

        private void OnCancel(InputAction.CallbackContext context)
        {
            _stateMachine.ChangeState(_context.ActionSelectionState);
        }
        
        private protected abstract CombatAction CreateOnConfirmAction(Unit unit, Tile target);

        private protected abstract bool IsValidTileOption(Tile tile);
        
        private protected abstract bool IsTileSelectable(Tile tile);

        private HashSet<Tile> GetValidTiles() => _context.CombatManager.Tiles.Values.Where(IsValidTileOption).ToHashSet();
        
        private HashSet<Tile> GetSelectableTiles(IEnumerable<Tile> tiles) => tiles.Where(IsTileSelectable).ToHashSet();
    }
}