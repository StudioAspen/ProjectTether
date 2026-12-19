using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat
{
    public class TurnQueue
    {
        private readonly CombatManager _combatManager;
        private readonly GlobalUnitTurnPrioritySO _globalUnitTurnPriority;
        private readonly int _predictedTurnsPerUnit;

        private readonly Dictionary<Unit, float> _nextTurnTimes = new();
        private readonly List<Unit> _unitQueue = new(); // Purposely left as a List instead of Queue so we can index it
        public IReadOnlyList<Unit> UnitQueue => _unitQueue;

        /// <summary>
        /// Invoked after the predicted turn queue is rebuilt, even if the unit order is unchanged.
        /// </summary>
        public event Action OnQueueChanged = delegate { };
        
        public readonly Comparer<Unit> UnitComparer; // Cached once outside to avoid recreating in Calculate loop

        private float _currentTime;

        public TurnQueue(CombatManager combatManager, GlobalUnitTurnPrioritySO globalUnitTurnPriority, int predictedTurnsPerUnit)
        {
            _combatManager = combatManager;
            _globalUnitTurnPriority = globalUnitTurnPriority;
            _predictedTurnsPerUnit = predictedTurnsPerUnit;

            UnitComparer = Comparer<Unit>.Create(CompareTurnPriority);
            UpdateQueue();
        }

        /// <summary>
        /// Rebuilds the predicted turn queue for active units with positive speed without advancing combat time.
        /// Removes schedules for absent or stopped units and preserves existing next-turn times for eligible units.
        /// Predicts the configured number of turns per unit, ordered by time, then faction and global unit priority.
        /// </summary>
        public void UpdateQueue()
        {
            List<Unit> allUnits = _combatManager.GetAllActiveUnits();
            
            List<Unit> activeUnits = new(_nextTurnTimes.Keys); // Use copy of keys because we are removing from the dictionary in a foreach loop
            foreach (Unit unit in activeUnits)
            {
                if(!allUnits.Contains(unit))
                    _nextTurnTimes.Remove(unit); // Remove times belonging to units no longer in combat
            }
            
            SortedDictionary<float, List<Unit>> unitTurnTimes = new();
            foreach (Unit unit in _combatManager.GetAllActiveUnits())
            {
                float speed = unit.Stats[Stat.SPE].GetFloatValue();
                if (speed <= 0)
                {
                    _nextTurnTimes.Remove(unit); // 0 speed units don't get to go
                    continue; 
                }
                
                // Initialize this unit's next turn only if it has no schedule yet
                if (!_nextTurnTimes.TryGetValue(unit, out float nextTurnTime))
                {
                    nextTurnTime = _currentTime + 1f / speed;
                    _nextTurnTimes.Add(unit, nextTurnTime);
                }
                
                for (int lookaheadTurn = 0; lookaheadTurn < _predictedTurnsPerUnit; lookaheadTurn++)
                {
                    float turnTime = nextTurnTime + lookaheadTurn / speed;
                    
                    // Get or create the list for this turn time.
                    if (!unitTurnTimes.TryGetValue(turnTime, out List<Unit> units))
                    {
                        units = new List<Unit>();
                        unitTurnTimes.Add(turnTime, units);
                    }
                    
                    units.Add(unit);
                }
            }
            
            _unitQueue.Clear();
            foreach (List<Unit> units in unitTurnTimes.Values)
            {
                units.Sort(UnitComparer); // Sort by faction, then by the faction's global unit priority list.
                _unitQueue.AddRange(units);
            }

            OnQueueChanged?.Invoke();
        }

        /// <summary>
        /// Gets the first unit in the current turn queue without consuming its turn or advancing combat time.
        /// </summary>
        /// <returns>The next queued unit, or null if the queue is empty.</returns>
        public Unit GetNextUnit()
        {
            if (_unitQueue.Count == 0)
                return null;
            
            return _unitQueue[0];
        }

        /// <summary>
        /// Gets the one-based position of the unit's next turn in the predicted queue.
        /// </summary>
        /// <returns>One if the unit is next, zero if it is not queued, or -1 if it is null.</returns>
        public int GetTurnsUntilUnit(Unit unit)
        {
            return unit == null ? -1 : _unitQueue.IndexOf(unit) + 1;
        }
        
        /// <summary>
        /// Consumes the first queued turn and advances combat time to that unit's scheduled turn time.
        /// Schedules only that unit's next turn using its current speed, or removes its schedule if speed is nonpositive,
        /// then rebuilds the queue while preserving other eligible units' next-turn times.
        /// </summary>
        /// <returns>The unit whose turn was consumed, or null if the queue is empty.</returns>
        public Unit ConsumeNextUnitTurn()
        {
            if (_unitQueue.Count == 0)
                return null;
            
            Unit nextUnit = GetNextUnit();
            _currentTime = _nextTurnTimes[nextUnit];
            
            float speed = nextUnit.Stats[Stat.SPE].GetFloatValue();
            if (speed > 0)
                _nextTurnTimes[nextUnit] = _currentTime + 1f / speed;
            else
                _nextTurnTimes.Remove(nextUnit);
            
            UpdateQueue();
            return nextUnit;
        }

        public void SpeedUpNextTurn(Unit unit, float speedMultiplier)
        {
            if (speedMultiplier <= 1f)
                return;

            ChangeNextTurnSpeedMultiplier(unit, 1f, speedMultiplier);
        }

        /// <summary>
        /// Replaces an existing next-turn speed bonus without compounding it on refresh.
        /// </summary>
        public void ChangeNextTurnSpeedMultiplier(Unit unit, float previousMultiplier, float nextMultiplier)
        {
            if (!_nextTurnTimes.TryGetValue(unit, out float nextTurnTime))
                return;

            float remainingDelay = nextTurnTime - _currentTime;
            _nextTurnTimes[unit] = _currentTime + remainingDelay *
                UnityEngine.Mathf.Max(1f, previousMultiplier) / UnityEngine.Mathf.Max(1f, nextMultiplier);

            UpdateQueue();
        }

        /// <summary>
        /// Compares units by faction first, then by their positions in that faction's global priority list.
        /// Units earlier in the list take priority over later or unlisted units.
        /// Breaks ties when sorting units scheduled for the same turn time.
        /// </summary>
        /// <returns>A negative value if A goes first, a positive value if B goes first, or zero if their priorities match.</returns>
        private int CompareTurnPriority(Unit a, Unit b)
        {
            int factionComparison = a.Data.Faction.CompareTo(b.Data.Faction);
            if (factionComparison != 0) // Factions are different so we don't need to consult global turn priority
                return factionComparison;

            return GetUnitPriority(a.Data).CompareTo(GetUnitPriority(b.Data));
        }
        
        /// <summary>
        /// Gets the unit's position in its faction's global priority list, where lower positions take priority.
        /// Missing settings, unsupported factions, and unlisted units receive the lowest priority.
        /// </summary>
        /// <returns>The zero-based list index, or int.MaxValue when no priority is configured for the unit.</returns>
        private int GetUnitPriority(UnitDataSO unitData)
        {
            if (_globalUnitTurnPriority == null)
                return int.MaxValue;

            List<UnitDataSO> priorities = unitData.Faction switch
            {
                Faction.Ally => _globalUnitTurnPriority.AllyUnitPriorities,
                Faction.Enemy => _globalUnitTurnPriority.EnemyUnitPriorities,
                _ => null
            };

            int index = priorities?.IndexOf(unitData) ?? -1;
            return index >= 0 ? index : int.MaxValue;
        }
    }
}
