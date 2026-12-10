using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Threat_Tracker;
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
        public readonly GlobalThreatValuesSO ThreatValues;
        public readonly GlobalSuitConstantsSO SuitConstants;

        private Dictionary<Vector3Int, Tile> _tiles = new();
        public IReadOnlyDictionary<Vector3Int, Tile> Tiles => _tiles;
        private List<Unit> _allUnits = new();

        public TurnQueue TurnQueue { get; }
        public Unit CurrentTurnUnit { get; private set; }
        public event Action<Unit> OnTurnStarted = delegate { };
        public event Action<Unit> OnTurnEnded = delegate { };

        public readonly CombatActionRunner CombatActionRunner;

        public BattleResult BattleResult { get; private set; } = BattleResult.InProgress;
        public bool IsBattleOver => BattleResult != BattleResult.InProgress;
        public event Action<BattleResult> OnBattleEnded = delegate { };
        
        /// <summary>
        /// Action invoked when a unit is damaged.
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item><description><c>IStatusEffectSource source</c>: The source of damage.</description></item>
        /// <item><description><c>Unit victim</c>: The unit targeted by the damage.</description></item>
        /// <item><description><c>int amount</c>: The actual damage taken.</description></item>
        /// </list>
        /// </remarks>
        public Action<IStatusEffectSource, Unit, int> OnUnitDamaged = delegate { };
        /// <summary>
        /// Action invoked when a unit is healed.
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item><description><c>IStatusEffectSource source</c>: The source of heal.</description></item>
        /// <item><description><c>Unit healedUnit</c>: The unit targeted by heal.</description></item>
        /// <item><description><c>int amount</c>: The actual damage healed.</description></item>
        /// </list>
        /// </remarks>
        public Action<IStatusEffectSource, Unit, int> OnUnitHealed = delegate { };
        /// <summary>
        /// Action invoked when a unit dies.
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item><description><c>Unit unit</c>: The unit who died.</description></item>
        /// </list>
        /// </remarks>
        public Action<Unit> OnUnitDeath = delegate { };

        public CombatManager(
            EncounterDataSO encounterData, 
            GlobalTierMultipliersSO tierMultipliers,
            GlobalAffinityMultipliersSO affinityMultipliers,
            GlobalDamageCalculationConstantsSO damageCalculationConstants,
            GlobalUnitTurnPrioritySO globalUnitTurnPriority, 
            int predictedTurnsPerUnit,
            GlobalThreatValuesSO threatValues,
            GlobalSuitConstantsSO suitConstants)
        {
            _encounterData = encounterData;
            
            TierMultipliers = tierMultipliers;
            AffinityMultipliers = affinityMultipliers;
            DamageCalculationConstants = damageCalculationConstants;
            ThreatValues = threatValues;
            SuitConstants = suitConstants;
            
            InitializeBattlefield();
            
            TurnQueue = new TurnQueue(this, globalUnitTurnPriority, predictedTurnsPerUnit);

            CombatActionRunner = new CombatActionRunner(this);
        }

        public void Dispose()
        {
            foreach (Tile tile in _tiles.Values)
                tile.Dispose();
            
            foreach (Unit unit in _allUnits)
                unit.Dispose();
            
            CombatActionRunner.Dispose();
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
            
            if (!CombatActionRunner.IsReady)
                return;
            
            EndCurrentTurn();
            
            // End turn effects may have ended the battle
            if (IsBattleOver)
                return;

            while (!IsBattleOver)
            {
                CurrentTurnUnit = TurnQueue.ConsumeNextUnitTurn();
                if (CurrentTurnUnit == null)
                {
                    Debug.LogError($"Current turn has no units in queue to select from");
                    return;
                }
                
                CurrentTurnUnit.StartTurn();
                
                // Start turn effects may have ended the battle
                UpdateBattleResult();
                if (IsBattleOver)
                    return;

                if (CurrentTurnUnit.Health.IsDead)
                {
                    CurrentTurnUnit = null;
                    continue;
                }
                
                OnTurnStarted?.Invoke(CurrentTurnUnit);
                return;
            }
        }

        public void EndCurrentTurn()
        {
            if (IsBattleOver)
                return;
            
            if (CurrentTurnUnit == null)
                return;

            if (!CombatActionRunner.IsReady)
                return;

            CurrentTurnUnit.EndTurn();
            OnTurnEnded?.Invoke(CurrentTurnUnit);
            CurrentTurnUnit = null;
            
            UpdateBattleResult();
        }

        /// <summary>
        /// Collects all units currently on combat tiles in cube-coordinate order, preserving each tile's unit order.
        /// Units removed from their tiles, including registered dead units, are excluded.
        /// </summary>
        /// <returns>A new list containing the units currently on combat tiles.</returns>
        public List<Unit> GetAllActiveUnits(Func<Unit, bool> filterFunc = null)
        {
            List<Unit> units = new();
            // Keep encounter tile/unit order deterministic for enemy tie priorities.
            foreach (Vector3Int coordinate in CubeTileCoordinates.GetAll())
            {
                if (!_tiles.TryGetValue(coordinate, out Tile tile))
                    continue;

                if (filterFunc == null)
                {
                    units.AddRange(tile.Units);
                    continue;
                }
                
                foreach (Unit unit in tile.Units)
                {
                    if(filterFunc(unit))
                        units.Add(unit);
                }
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
            
            OnUnitDeath?.Invoke(unit);
        }

        public void UpdateBattleResult()
        {
            BattleResult = DetermineBattleResult();
            
            if(IsBattleOver)
                OnBattleEnded?.Invoke(BattleResult);
        }
        
        private BattleResult DetermineBattleResult()
        {
            if (!HasActiveUnitsOfFaction(Faction.Ally))
                return BattleResult.Lose;

            if (!HasActiveUnitsOfFaction(Faction.Enemy))
                return BattleResult.Win;

            return BattleResult.InProgress;
        }
        
        private bool HasActiveUnitsOfFaction(Faction faction)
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
