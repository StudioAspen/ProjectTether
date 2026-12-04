using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Persistent_Data;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public class CombatManagerBehavior : MonoBehaviour
    {
        public CombatManager CombatManager { get; private set; }
        
        [SerializeField, Required] private EncounterDataSO _fallbackEncounterData;
        [SerializeField, Min(1)] private int _turnOrderQueueSize = TurnOrderQueue.DefaultQueueSize;

        private void Awake()
        {
            EncounterDataSO currentEncounterData = GameSession.Instance.CurrentEncounterData;
            if (currentEncounterData == null)
            {
                Debug.LogWarning($"No current EncounterData in GameSession, falling back to {_fallbackEncounterData.name} data.");
                currentEncounterData = _fallbackEncounterData;
            }

            if (currentEncounterData == null)
            {
                Debug.LogWarning($"No current EncounterData in GameSession AND no fallback EncounterData. CombatManager will not be initialized");
                return;
            }
            
            CombatManager = new CombatManager(currentEncounterData, _turnOrderQueueSize);
        }

        [Button("Start Battle")]
        public void StartBattle()
        {
            CombatManager?.StartBattle();
        }
    }
    
    public class CombatManager
    {
        private EncounterDataSO _encounterData;

        private Dictionary<Vector3Int, Tile> _tiles = new();
        public IReadOnlyDictionary<Vector3Int, Tile> Tiles => _tiles;

        public TurnOrderQueue TurnOrder { get; }

        public CombatManager(EncounterDataSO encounterData, int turnOrderQueueSize = TurnOrderQueue.DefaultQueueSize)
        {
            _encounterData = encounterData;
            
            InitializeTiles();
            TurnOrder = new TurnOrderQueue(this, turnOrderQueueSize);
        }

        private void InitializeTiles()
        {
            for (int tileIndex = 0; tileIndex < _encounterData.TileUnitLists.Count; tileIndex++)
            {
                EncounterDataSO.UnitListWrapper unitListWrapper = _encounterData.TileUnitLists[tileIndex];
                Vector3Int cubeCoordinates = CubeTileCoordinates.GetCoordinate(tileIndex);
                
                Tile tile = new Tile(this, cubeCoordinates);
                
                foreach (UnitDataSO unitData in unitListWrapper.Units)
                {
                    if (unitData == null)
                        continue;
                    
                    if (!tile.TryAddUnit(new Unit(tile, unitData)))
                        Debug.LogWarning($"Could not add {unitData.name} to tile {tileIndex}.");
                }
                
                _tiles.Add(cubeCoordinates, tile);
            }
        }

        public void StartBattle()
        {
            TurnOrder.CalculateQueue();
        }

        public List<Unit> GetAllUnits()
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
    }

    public class TurnOrderQueue
    {
        public const int DefaultQueueSize = 10;
        
        private readonly CombatManager _combatManager;
        private readonly int _queueSize;

        private Dictionary<Unit, UnitTurnSchedule> _unitSchedules = new();
        private List<TurnEntry> _entries = new();
        public IReadOnlyList<TurnEntry> Entries => _entries;

        // The next action number, independent of each unit's scheduled time.
        public int Turn { get; private set; } = 1;
        public double CurrentTime { get; private set; }
        
        public TurnOrderQueue(CombatManager combatManager, int queueSize = DefaultQueueSize)
        {
            if (queueSize < 1)
                throw new ArgumentOutOfRangeException(nameof(queueSize));

            _combatManager = combatManager;
            _queueSize = queueSize;
        }

        public void CalculateQueue()
        {
            List<(Unit unit, double scheduledTime, int encounterOrder)> futureTurns = GetFutureTurns();
            futureTurns.Sort((first, second) =>
            {
                int timeComparison = first.scheduledTime.CompareTo(second.scheduledTime);
                if (timeComparison != 0)
                    return timeComparison;

                int factionComparison = GetFactionPriority(first.unit.Data.Faction)
                    .CompareTo(GetFactionPriority(second.unit.Data.Faction));
                if (factionComparison != 0)
                    return factionComparison;

                return first.encounterOrder.CompareTo(second.encounterOrder);
            });

            _entries.Clear();
            for (int turnIndex = 0; turnIndex < futureTurns.Count && _entries.Count < _queueSize; turnIndex++)
            {
                (Unit unit, double scheduledTime, int encounterOrder) futureTurn = futureTurns[turnIndex];
                List<Unit> units = new() { futureTurn.unit };

                if (futureTurn.unit.Data.Faction == Faction.Ally)
                {
                    while (turnIndex + 1 < futureTurns.Count)
                    {
                        (Unit unit, double scheduledTime, int encounterOrder) nextTurn = futureTurns[turnIndex + 1];
                        if (nextTurn.scheduledTime != futureTurn.scheduledTime || nextTurn.unit.Data.Faction != Faction.Ally)
                            break;

                        units.Add(nextTurn.unit);
                        turnIndex++;
                    }
                }

                _entries.Add(new TurnEntry(futureTurn.scheduledTime, units));
            }
        }

        public bool TryAdvanceTurn(Unit unit)
        {
            CalculateQueue();
            if (_entries.Count == 0 || !_entries[0].Units.Contains(unit))
                return false;

            CurrentTime = _entries[0].ScheduledTime;
            _unitSchedules[unit].ActionCount++;
            Turn++;

            // Other allies in the choice entry still have their turn at the same time.
            CalculateQueue();
            return true;
        }

        private List<(Unit unit, double scheduledTime, int encounterOrder)> GetFutureTurns()
        {
            List<Unit> units = _combatManager.GetAllUnits();
            List<(Unit unit, double scheduledTime, int encounterOrder)> futureTurns = new();
            Dictionary<Unit, UnitTurnSchedule> unitSchedules = new();

            for (int unitIndex = 0; unitIndex < units.Count; unitIndex++)
            {
                Unit unit = units[unitIndex];
                if (unit.Health.IsDead)
                    continue;

                float speed = unit.Stats[Stat.SPE].GetFloatValue();
                if (speed <= 0 || float.IsNaN(speed) || float.IsInfinity(speed))
                    continue;

                // Speed changes preserve the pending action and affect later intervals.
                if (!_unitSchedules.TryGetValue(unit, out UnitTurnSchedule schedule))
                {
                    schedule = new UnitTurnSchedule
                    {
                        StartTime = CurrentTime,
                        ActionCount = 1,
                        Speed = speed
                    };
                }
                else if (schedule.Speed != speed)
                {
                    schedule.StartTime = schedule.ScheduledTime;
                    schedule.ActionCount = 0;
                    schedule.Speed = speed;
                }

                unitSchedules.Add(unit, schedule);

                // This many actions per unit is sufficient to fill the preview, including allied choices.
                for (int turnsAfter = 0; turnsAfter < _queueSize; turnsAfter++)
                {
                    double futureTime = schedule.StartTime + ((double)schedule.ActionCount + turnsAfter) / speed;
                    futureTurns.Add((unit, futureTime, unitIndex));
                }
            }

            // Removed, dead, and stopped units no longer retain a pending action.
            _unitSchedules = unitSchedules;
            return futureTurns;
        }

        private static int GetFactionPriority(Faction faction)
        {
            switch (faction)
            {
                case Faction.Ally: return 0;
                case Faction.Enemy: return 1;
                default: return 2;
            }
        }

        private class UnitTurnSchedule
        {
            public double StartTime;
            public int ActionCount;
            public float Speed;

            // Calculate from the action count to avoid accumulating rounding errors each turn.
            public double ScheduledTime => StartTime + (double)ActionCount / Speed;
        }
    }

    public class TurnEntry
    {
        public double ScheduledTime { get; }
        public IReadOnlyList<Unit> Units { get; }

        public TurnEntry(double scheduledTime, List<Unit> units)
        {
            ScheduledTime = scheduledTime;
            Units = units.AsReadOnly();
        }
    }
}
