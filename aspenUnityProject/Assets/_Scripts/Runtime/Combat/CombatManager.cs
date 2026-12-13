using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.CombatStates;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Threat_Tracker;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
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

        public readonly TurnQueue TurnQueue;
        public Unit CurrentTurnUnit { get; private set; }
        
        public readonly StateMachine<CombatManager> StateMachine;
        public readonly Stack<CombatState> StateStack = new();
        private readonly GetNextUnitState _rootState;

        private enum CombatStatus
        {
            NotStarted,
            InProgress,
            BattleOver,
            Cancelled
        }

        private CombatStatus _combatStatus;
        public bool IsChoosingAction => _combatStatus == CombatStatus.InProgress && !StateMachine.HasPendingTransition &&
            StateMachine.CurrentState is PickActionState;

        public BattleResult BattleResult { get; private set; } = BattleResult.InProgress;
        public bool IsBattleOver => _combatStatus == CombatStatus.BattleOver;
        public bool IsStopped => _combatStatus is CombatStatus.Cancelled or CombatStatus.BattleOver;
        public event Action<BattleResult> OnBattleEnded = delegate { };
        
        /// <summary>
        /// Action invoked when a unit is damaged.
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item><description><c>IStatusEffectSource source</c>: The source of damage.</description></item>
        /// <item><description><c>Unit victim</c>: The unit targeted by the damage.</description></item>
        /// <item><description><c>DamageResult result</c>: The actual damage taken and hit metadata.</description></item>
        /// </list>
        /// </remarks>
        public Action<IStatusEffectSource, Unit, DamageResult> OnUnitDamaged = delegate { };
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

            StateMachine = new StateMachine<CombatManager>(this);
            _rootState = new GetNextUnitState(StateMachine, this);
        }

        public void Dispose()
        {
            CancelCombat();
            foreach (Tile tile in _tiles.Values)
                tile.Dispose();
            
            foreach (Unit unit in _allUnits)
                unit.Dispose();
            
            OnBattleEnded = null;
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
                Vector3Int cubeCoordinates = CombatHexGrid.GetCoordinate(tileIndex);
                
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

        public void SetCurrentTurnUnit(Unit unit)
        {
            CurrentTurnUnit = unit;
        }

        public void StartCombat()
        {
            if (_combatStatus != CombatStatus.NotStarted)
                return;
            
            _combatStatus = CombatStatus.InProgress;
            ChangeToNextState();
        }

        public void ChangeToNextState()
        {
            if (_combatStatus != CombatStatus.InProgress || StateMachine.HasPendingTransition)
                return;

            CombatState next = StateStack.Count > 0 ? StateStack.Pop() : _rootState;
            StateMachine.ChangeState(next, true);
        }

        // Supplying the completed state is essential when several composite children are playing.
        public void ChangeToNextState(CombatState state)
        {
            if (_combatStatus != CombatStatus.InProgress)
                return;
            
            if (ReferenceEquals(StateMachine.CurrentState, state))
                ChangeToNextState();
            else if (StateMachine.CurrentState is CompositeState composite)
                composite.CompleteChild(state);
        }

        public void PushState(CombatState state)
        {
            if (_combatStatus is not (CombatStatus.Cancelled or CombatStatus.BattleOver))
                StateStack.Push(state);
        }

        public CombatState PeekState()
        {
            return StateStack.Count > 0 ? StateStack.Peek() : null;
        }

        public CombatState PopState()
        {
            return StateStack.Pop();
        }

        public void CancelCombat()
        {
            if (_combatStatus is CombatStatus.Cancelled or CombatStatus.BattleOver)
                return;
            
            _combatStatus = CombatStatus.Cancelled;
            ClearStates();
        }

        private void ClearStates()
        {
            StateStack.Clear();
            StateMachine.Dispose();
            SetCurrentTurnUnit(null);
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
            foreach (Vector3Int coordinate in CombatHexGrid.GetAll())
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
            if (_combatStatus is CombatStatus.BattleOver or CombatStatus.Cancelled)
                return;
            
            BattleResult = DetermineBattleResult();
            if (BattleResult != BattleResult.InProgress)
            {
                _combatStatus = CombatStatus.BattleOver;
                ClearStates();
                OnBattleEnded?.Invoke(BattleResult);
            }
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
