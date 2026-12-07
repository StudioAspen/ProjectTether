using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public class CombatManager
    {
        private readonly EncounterDataSO _encounterData;
        public readonly GlobalTierMultipliersSO TierMultipliers;
        public readonly GlobalAffinityMultipliersSO AffinityMultipliers;
        public readonly GlobalDamageCalculationConstantsSO DamageCalculationConstants;

        private Dictionary<Vector3Int, Tile> _tiles = new();
        public IReadOnlyDictionary<Vector3Int, Tile> Tiles => _tiles;
        private List<Unit> _allUnits = new();

        public TurnQueue TurnQueue { get; }
        public Unit CurrentTurnUnit { get; private set; }
        public event Action<Unit> OnTurnStart = delegate { };
        public event Action<Unit> OnTurnEnd = delegate { };

        public CombatAction PendingAction { get; private set; }
        public bool IsPendingAction => PendingAction != null;
        public bool IsBattleOver => !HasActiveUnitsOfFaction(Faction.Enemy) ||
                                    !HasActiveUnitsOfFaction(Faction.Ally);
        public event Action<CombatAction> OnActionStarted = delegate { };
        public event Action<CombatAction> OnActionCompleted = delegate { };

        public CombatManager(
            EncounterDataSO encounterData, 
            GlobalTierMultipliersSO tierMultipliers,
            GlobalAffinityMultipliersSO affinityMultipliers,
            GlobalDamageCalculationConstantsSO damageCalculationConstants,
            GlobalUnitTurnPrioritySO globalUnitTurnPriority, 
            int predictedTurnsPerUnit)
        {
            _encounterData = encounterData;
            TierMultipliers = tierMultipliers;
            AffinityMultipliers = affinityMultipliers;
            DamageCalculationConstants = damageCalculationConstants;
            
            InitializeBattlefield();
            TurnQueue = new TurnQueue(this, globalUnitTurnPriority, predictedTurnsPerUnit);
        }

        public void Dispose()
        {
            foreach (Tile tile in _tiles.Values)
                tile.Dispose();
            
            foreach (Unit unit in _allUnits)
                unit.Dispose();
        }

        /// <summary>
        /// Creates runtime tiles at the encounter's cube coordinates and populates them with new unit instances.
        /// Skips missing unit data and logs a warning when a tile cannot accept a unit.
        /// </summary>
        private void InitializeBattlefield()
        {
            for (int tileIndex = 0; tileIndex < _encounterData.TileUnitLists.Count; tileIndex++)
            {
                EncounterDataSO.UnitListWrapper unitListWrapper = _encounterData.TileUnitLists[tileIndex];
                Vector3Int cubeCoordinates = CubeTileCoordinates.GetCoordinate(tileIndex);
                
                Tile tile = new Tile(this, cubeCoordinates, unitListWrapper.Terrain);
                
                foreach (UnitDataSO unitData in unitListWrapper.Units)
                {
                    if (unitData == null)
                        continue;

                    Unit unit = new Unit(unitData, this);
                    if (!tile.TryAddUnit(unit))
                    {
                        Debug.LogWarning($"Could not add {unitData.name} to tile {tileIndex}.");
                        unit.Dispose();
                        continue;
                    }
                    
                    _allUnits.Add(unit);
                }
                
                _tiles.Add(cubeCoordinates, tile);
            }
        }

        public void StartNextTurn()
        {
            if (IsBattleOver)
                return;
            
            if (IsPendingAction)
                return;
            
            EndCurrentTurn();
            
            CurrentTurnUnit = TurnQueue.ConsumeNextUnitTurn();
            if (CurrentTurnUnit == null)
            {
                Debug.LogError($"Current turn has no units in queue to select from");
                return;
            }
            
            OnTurnStart?.Invoke(CurrentTurnUnit);
            CurrentTurnUnit.StartTurn();
        }

        public void EndCurrentTurn()
        {
            if (IsBattleOver)
                return;
            
            if (CurrentTurnUnit == null)
                return;

            if (IsPendingAction)
                return;

            CurrentTurnUnit.EndTurn();
            OnTurnEnd?.Invoke(CurrentTurnUnit);
            CurrentTurnUnit = null;
        }

        public void StartAction(CombatAction action)
        {
            if (IsBattleOver)
                return;
            
            if (action == null)
                return;
            
            if (IsPendingAction)
            {
                Debug.LogWarning($"Failed to start action, {PendingAction.GetType()} is still pending");
                return;
            }

            PendingAction = action;
            if (!action.CanStart())
            {
                PendingAction = null;
                return;
            }
            
            action.Start();
            OnActionStarted?.Invoke(action);
        }

        public void ResolvePendingAction(CombatAction action)
        {
            if (action == null || !ReferenceEquals(PendingAction, action))
                return;
            
            action.Resolve();
            
            if(action.CanComplete())
                ForceCompletePendingAction(action);
        }

        public Action CreatePendingActionCompletionCallback()
        {
            CombatAction action = PendingAction;
            bool reported = false;

            return () =>
            {
                if (reported)
                    return;

                reported = true;

                if (action == null || !ReferenceEquals(PendingAction, action))
                    return;

                action.AddCompletionProgress();

                if (action.CanComplete())
                    ForceCompletePendingAction(action);
            };
        }
        
        private void ForceCompletePendingAction(CombatAction action)
        {
            if (action == null || !ReferenceEquals(PendingAction, action))
                return;
            
            PendingAction = null;
            action.Complete();
            OnActionCompleted?.Invoke(action);
        }

        /// <summary>
        /// Collects all units currently on combat tiles in cube-coordinate order, preserving each tile's unit order.
        /// Units removed from their tiles, including registered dead units, are excluded.
        /// </summary>
        /// <returns>A new list containing the units currently on combat tiles.</returns>
        public List<Unit> GetAllActiveUnits()
        {
            List<Unit> units = new();
            // Keep encounter tile/unit order deterministic for enemy tie priorities.
            foreach (Vector3Int coordinate in CubeTileCoordinates.GetAll())
            {
                if (_tiles.TryGetValue(coordinate, out Tile tile))
                    units.AddRange(tile.Units);
            }

            return units;
        }

        /// <summary>
        /// Removes a dead unit from its tile, stores it in the dead-unit list, and rebuilds the turn queue.
        /// Leaves combat state unchanged if the unit is still alive.
        /// </summary>
        /// <param name="unit">The unit whose death is being registered.</param>
        public void RegisterUnitDeath(Unit unit)
        {
            if (!unit.Health.IsDead)
            {
                Debug.LogWarning($"Unit {unit.Data.DisplayName} didn't actually die, skipping death register");
                return;
            }
            
            unit.Tile.RemoveUnit(unit);
            
            TurnQueue.UpdateQueue();
        }

        public bool HasActiveUnitsOfFaction(Faction faction)
        {
            foreach (Tile tile in _tiles.Values)
            {
                foreach (Unit unit in tile.Units)
                {
                    if (unit.Data.Faction == faction)
                        return true;
                }
            }

            return false;
        }
    }
}
