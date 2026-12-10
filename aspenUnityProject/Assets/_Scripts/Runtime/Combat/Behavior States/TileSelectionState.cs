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
        private protected TileBehavior _selectedTileBehavior;

        public Tile SelectedTile => _selectedTileBehavior.Tile;
        public event Action<Tile> OnTileSelected = delegate { };
        
        protected TileSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }
        
        public override void Enter()
        {
            _selectedTileBehavior = _context.TileBehaviors[_context.CombatManager.CurrentTurnUnit.Tile];
            
            // Highlight valid tiles
            HashSet<Tile> validTiles = GetValidTiles();
            HashSet<Tile> selectableTiles = GetSelectableTiles(validTiles);
            foreach (Tile validTile in validTiles)
            {
                Color color = selectableTiles.Contains(validTile) ? _context.SelectableTileColor : _context.NotSelectableTileColor;
                
                TileBehavior tileBehavior = _context.TileBehaviors[validTile];
                tileBehavior.Highlight(true, color);
            }
            
            _selectedTileBehavior.Highlight(true, _context.SelectedTileColor);
            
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
            if (!CubeTileCoordinates.TryGetClosestCubeCoordinate(moveInput, _selectedTileBehavior.Tile.CubeCoordinates,
                    selectableTiles.Select(tile => tile.CubeCoordinates).ToList(), out Vector3Int closestCoordinate))
                return;
            Tile targetTile = _context.CombatManager.Tiles[closestCoordinate];
            
            _selectedTileBehavior.Highlight(true, selectableTiles.Contains(_selectedTileBehavior.Tile) ? _context.SelectableTileColor : _context.NotSelectableTileColor);
            _selectedTileBehavior = _context.TileBehaviors[targetTile];
            _selectedTileBehavior.Highlight(true, _context.SelectedTileColor);
            
            OnTileSelected?.Invoke(targetTile);
        }
        
        private protected virtual void OnConfirm(InputAction.CallbackContext context)
        {
            if (!IsValidTileOption(_selectedTileBehavior.Tile) || !IsTileSelectable(_selectedTileBehavior.Tile))
                return;

            CombatAction onConfirmAction =
                CreateOnConfirmAction(_context.CombatManager.CurrentTurnUnit, _selectedTileBehavior.Tile);
            if (onConfirmAction == null || !onConfirmAction.CanStart())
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

        /// <summary>
        /// Returns existing tiles within the given AoE radius, excluding the center.
        /// Intervening tiles do not block the area.
        /// </summary>
        private protected static List<Tile> GetNeighboringTiles(Tile center, int range)
        {
            if (center == null)
                throw new ArgumentNullException(nameof(center));

            List<Tile> neighbors = new List<Tile>();
            foreach (Vector3Int coordinate in CubeTileCoordinates.GetNeighboringCoordinates(center.CubeCoordinates, range))
            {
                if (center.CombatManager.Tiles.TryGetValue(coordinate, out Tile tile))
                    neighbors.Add(tile);
            }

            return neighbors;
        }

        /// <summary>
        /// Returns tiles reachable in at most range adjacent steps, excluding the center.
        /// Every entered tile must pass the filter; rejected tiles block traversal.
        /// The starting tile does not need to pass the filter.
        /// </summary>
        private protected static List<Tile> GetReachableTiles(Tile center, int range, Func<Tile, bool> isValidTile)
        {
            if (center == null)
                throw new ArgumentNullException(nameof(center));
            if (range < 0)
                throw new ArgumentOutOfRangeException(nameof(range));
            if (isValidTile == null)
                throw new ArgumentNullException(nameof(isValidTile));

            List<Tile> reachable = new List<Tile>();
            HashSet<Vector3Int> visited = new HashSet<Vector3Int> { center.CubeCoordinates };
            Queue<(Tile tile, int distance)> pending = new Queue<(Tile tile, int distance)>();
            pending.Enqueue((center, 0));

            while (pending.Count > 0)
            {
                (Tile current, int distance) = pending.Dequeue();
                if (distance >= range)
                    continue;

                foreach (Vector3Int coordinate in CubeTileCoordinates.GetNeighboringCoordinates(current.CubeCoordinates))
                {
                    if (!visited.Add(coordinate) ||
                        !center.CombatManager.Tiles.TryGetValue(coordinate, out Tile tile) ||
                        !isValidTile(tile))
                        continue;

                    reachable.Add(tile);
                    pending.Enqueue((tile, distance + 1));
                }
            }

            return reachable;
        }

        private HashSet<Tile> GetValidTiles() => _context.CombatManager.Tiles.Values.Where(IsValidTileOption).ToHashSet();
        
        private HashSet<Tile> GetSelectableTiles(IEnumerable<Tile> tiles) => tiles.Where(IsTileSelectable).ToHashSet();
    }
}
