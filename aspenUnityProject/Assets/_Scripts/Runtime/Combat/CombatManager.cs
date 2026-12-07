using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Encounter;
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

        private List<Unit> _deadUnits = new();

        public TurnQueue TurnQueue { get; }
        public Unit CurrentTurnUnit { get; private set; }
        public event Action<Unit> OnTurnStart = delegate { };
        public event Action<Unit> OnTurnEnd = delegate { };

        public (Unit attacker, Tile targetTile)? PendingBasicAttack { get; private set; }
        public event Action<Unit, Tile> OnBasicAttackStarted = delegate { };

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
            
            foreach (Unit unit in _deadUnits)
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
                    
                    if (!tile.TryAddUnit(new Unit(unitData, this)))
                        Debug.LogWarning($"Could not add {unitData.name} to tile {tileIndex}.");
                }
                
                _tiles.Add(cubeCoordinates, tile);
            }
        }

        public void StartNextTurn()
        {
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
            if (CurrentTurnUnit == null)
                return;

            CurrentTurnUnit.EndTurn();
            OnTurnEnd?.Invoke(CurrentTurnUnit);
            CurrentTurnUnit = null;
        }

        public void MoveUnit(Unit unit, Tile tile)
        {
            if (!unit.TryMoveTo(tile))
            {
                Debug.LogWarning($"Failed to move unit {unit.Data.DisplayName} to tile at {tile.CubeCoordinates}");
                return;
            }
        }

        public void StartUnitBasicAttackOnTile(Unit attacker, Tile targetTile)
        {
            if (!targetTile.CanBeAttackedByFaction(attacker.Data.Faction))
                return;
            
            if (PendingBasicAttack != null)
                return;

            PendingBasicAttack = (attacker, targetTile);
            OnBasicAttackStarted?.Invoke(attacker, targetTile);
        }

        public void CompleteBasicAttackImpact(Unit attacker, Tile targetTile)
        {
            if (PendingBasicAttack == null)
                return;

            if (PendingBasicAttack.Value.attacker != attacker || PendingBasicAttack.Value.targetTile != targetTile)
                return;

            PendingBasicAttack = null;

            List<Unit> targetUnits = new(targetTile.Units); // Make a copy because units may be removed from death
            foreach (Unit targetUnit in targetUnits)
                attacker.BasicAttack(targetUnit);
            
            EndCurrentTurn();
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
            _deadUnits.Add(unit);
            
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
