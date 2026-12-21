using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Managers;
using _Scripts.Runtime.State_Machine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public abstract class TileSelectionState : CombatManagerBehaviorState
    {
        private protected TileBehavior _selectedTileBehavior;

        private protected override bool UIInputEnabled => false;
        private protected override bool TileSelectInputEnabled => true;

        public Tile SelectedTile => _selectedTileBehavior.Tile;
        /// <summary>
        /// Invoked after navigation input updates the selection, even if the selected tile stays the same.
        /// </summary>
        public event Action<Tile> OnTileSelected = delegate { };
        
        private protected TileSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }
        
        public override void Enter()
        {
            _selectedTileBehavior = _context.TileBehaviors[_context.CombatManager.CurrentTurnUnit.Tile];
            
            HashSet<Tile> candidates = GetCandidateTiles().ToHashSet();
            RefreshTileVisuals(candidates, GetSelectableTiles(candidates));
            
            InputManager.Instance.Actions.TileSelect.Move.performed += OnMove;
            InputManager.Instance.Actions.TileSelect.Confirm.performed += OnConfirm;
            InputManager.Instance.Actions.TileSelect.Cancel.performed += OnCancel;

            base.Enter();
        }
        
        public override void Exit()
        {
            foreach (TileBehavior tileBehavior in _context.TileBehaviors.Values)
                tileBehavior.ChangeVisualState(TileBehavior.VisualState.None);
            
            if (InputManager.Instance != null)
            {
                InputManager.Instance.Actions.TileSelect.Move.performed -= OnMove;
                InputManager.Instance.Actions.TileSelect.Confirm.performed -= OnConfirm;
                InputManager.Instance.Actions.TileSelect.Cancel.performed -= OnCancel;
            }

            base.Exit();
        }
        
        private void OnMove(InputAction.CallbackContext context)
        {
            Vector2 moveInput = context.ReadValue<Vector2>();

            HashSet<Tile> candidates = GetCandidateTiles().ToHashSet();
            HashSet<Tile> selectableTiles = GetSelectableTiles(candidates);
            if (!CombatHexGrid.TryGetClosestCubeCoordinate(moveInput, _selectedTileBehavior.Tile.CubeCoordinates,
                    selectableTiles.Select(tile => tile.CubeCoordinates).ToList(), out Vector3Int closestCoordinate))
                return;
            Tile targetTile = _context.CombatManager.Tiles[closestCoordinate];
            
            _selectedTileBehavior = _context.TileBehaviors[targetTile];
            RefreshTileVisuals(candidates, selectableTiles);
            
            OnTileSelected?.Invoke(targetTile);
        }
        
        private void OnConfirm(InputAction.CallbackContext context)
        {
            if (!GetCandidateTiles().Contains(_selectedTileBehavior.Tile) || !IsTileSelectable(_selectedTileBehavior.Tile))
                return;

            Confirm();
        }

        private protected abstract void Confirm();

        private void OnCancel(InputAction.CallbackContext context)
        {
            _stateMachine.ChangeState(_context.ActionSelectionState);
        }
        
        private protected abstract IEnumerable<Tile> GetCandidateTiles();
        
        private protected abstract bool IsTileSelectable(Tile tile);

        private protected virtual IEnumerable<Tile> GetSelectedAreaTiles(Tile center)
        {
            return new[] { center };
        }

        private void RefreshTileVisuals(HashSet<Tile> candidates, HashSet<Tile> selectableTiles)
        {
            HashSet<Tile> selectedArea = selectableTiles.Contains(SelectedTile)
                ? GetSelectedAreaTiles(SelectedTile).ToHashSet()
                : new HashSet<Tile>();

            foreach (TileBehavior tileBehavior in _context.TileBehaviors.Values)
            {
                Tile tile = tileBehavior.Tile;
                TileBehavior.VisualState visualState;
                if (tile == SelectedTile)
                    visualState = TileBehavior.VisualState.Cursor;
                else if (selectedArea.Contains(tile))
                    visualState = TileBehavior.VisualState.SelectedArea;
                else if (selectableTiles.Contains(tile))
                    visualState = TileBehavior.VisualState.Valid;
                else if (candidates.Contains(tile))
                    visualState = TileBehavior.VisualState.Invalid;
                else
                    visualState = TileBehavior.VisualState.None;

                tileBehavior.ChangeVisualState(visualState);
            }
        }

        private HashSet<Tile> GetSelectableTiles(IEnumerable<Tile> tiles)
        {
            return tiles.Where(IsTileSelectable).ToHashSet();
        }
    }
}
