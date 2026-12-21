using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_States;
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
        public readonly GlobalConfigSO Config;

        private Dictionary<Vector3Int, Tile> _tiles = new();
        public IReadOnlyDictionary<Vector3Int, Tile> Tiles => _tiles;
        private List<Unit> _allUnits = new();

        public readonly TurnQueue TurnQueue;
        public Unit CurrentTurnUnit { get; private set; }
        
        public readonly StateMachine<CombatManager> StateMachine;
        public readonly Stack<CombatState> StateStack = new();
        private readonly GetNextUnitState _rootState;
        public readonly ProcessReactionsState ProcessReactionsState;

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
        /// <summary>
        /// Invoked when combat ends, with the final battle result.
        /// </summary>
        public event Action<BattleResult> OnBattleEnded = delegate { };

        /// <summary>
        /// Invoked when a unit starts its turn after committing its first action or pass.
        /// </summary>
        public event Action<Unit> OnTurnStart = delegate { };
        /// <summary>
        /// Invoked when a unit ends its turn.
        /// </summary>
        public event Action<Unit> OnTurnEnd = delegate { };
        
        /// <summary>
        /// Invoked when damage is applied, before death notifications, with actual health lost and hit metadata.
        /// </summary>
        public event Action<ResolvedDamageResult> OnUnitDamaged = delegate { };
        /// <summary>
        /// Invoked after lethal damage is applied, with the damage source and defeated unit.
        /// </summary>
        public event Action<ResolvedDamageResult> OnUnitKilled = delegate { };
        /// <summary>
        /// Invoked when a unit is healed, with the source, healed unit, and actual health restored.
        /// </summary>
        public event Action<(CombatCause cause, Unit healedUnit, int healAmount)> OnUnitHealed = delegate { };
        /// <summary>
        /// Invoked when a unit dies.
        /// </summary>
        public event Action<Unit> OnUnitDeath = delegate { };

        public CombatManager(EncounterDataSO encounterData, GlobalConfigSO globalConfig)
        {
            _encounterData = encounterData;
            Config = globalConfig;
            
            InitializeBattlefield();
            
            TurnQueue = new TurnQueue(this, Config.UnitTurnPriority, Config.PredictedTurnsPerUnit);

            StateMachine = new StateMachine<CombatManager>(this);
            _rootState = new GetNextUnitState(StateMachine, this);
            ProcessReactionsState = new ProcessReactionsState(StateMachine, this);

            // Apply passives
            foreach (Unit unit in _allUnits)
                unit.Suit.ApplyPassiveEffectsToUnit(unit);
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

        private void ChangeToNextState()
        {
            if (_combatStatus != CombatStatus.InProgress || StateMachine.HasPendingTransition)
                return;
            
            RemoveDeadUnitsFromTiles();
            UpdateBattleResult();
            if (IsStopped)
                return;

            CombatState next = StateStack.Count > 0 ? StateStack.Pop() : _rootState;
            StateMachine.ChangeState(next, true);
        }

        public void CompleteState(CombatState state)
        {
            if (_combatStatus != CombatStatus.InProgress || state == null)
                return;

            if (ReferenceEquals(StateMachine.CurrentState, state))
            {
                ChangeToNextState();
                return;
            }

            if (StateMachine.CurrentState is CombatState current)
                current.TryCompleteChild(state);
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

        public void NotifyTurnStart(Unit unit)
        {
            OnTurnStart?.Invoke(unit);
        }

        public void NotifyTurnEnd(Unit unit)
        {
            OnTurnEnd?.Invoke(unit);
        }

        internal void NotifyUnitDamaged(ResolvedDamageResult result)
        {
            bool killed = result.AppliedDamage > 0 && result.Target.Health.IsDead;
            OnUnitDamaged?.Invoke(result);

            if (killed)
                OnUnitKilled?.Invoke(result);
        }

        internal void NotifyUnitHealed(CombatCause cause, Unit unit, int healAmount)
        {
            OnUnitHealed?.Invoke((cause, unit, healAmount));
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
        /// Collects units currently on combat tiles in the canonical center-out order, preserving each tile's unit order.
        /// Units removed from their tiles, including registered dead units, are excluded.
        /// </summary>
        /// <param name="filterFunc">An optional predicate that units must satisfy to be included.</param>
        /// <returns>A new list containing the matching units currently on combat tiles.</returns>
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

        public void RemoveDeadUnitsFromTiles()
        {
            var activeUnits = GetAllActiveUnits();
            foreach (Unit unit in activeUnits)
            {
                if (unit.Health.IsDead)
                    RegisterUnitDeath(unit);
            }
        }
        
        /// <summary>
        /// Removes a dead unit from its tile, rebuilds the turn queue, and notifies death listeners.
        /// Leaves combat state unchanged if the unit is still alive.
        /// </summary>
        /// <param name="unit">The unit whose death is being registered.</param>
        private void RegisterUnitDeath(Unit unit)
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

        private void UpdateBattleResult()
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
