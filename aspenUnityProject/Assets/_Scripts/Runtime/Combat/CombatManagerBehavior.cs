using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Persistent_Data;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public class CombatManagerBehavior : MonoBehaviour
    {
        public CombatManager CombatManager { get; private set; }
        
        [SerializeField, Required] private GlobalUnitTurnPrioritySO _globalUnitTurnPriority;
        [SerializeField, Required] private EncounterDataSO _fallbackEncounterData;
        
        [field: SerializeField, Min(5), InfoBox("Must be greater than the intended display queue size")] 
        public int PredictedTurnsPerUnit { get; private set; } = 10;
        
        [Header("Scene Setup")]
        [SerializeField] private List<TileBehavior> _tileBehaviors = new();
        private List<UnitBehavior> _unitBehaviors = new();
        
        [Header("Debug")]
        [ShowInInspector] private List<UnitDataSO> _debugQueue => CombatManager?.TurnOrderQueue.UnitQueue.Take(PredictedTurnsPerUnit).Select(unit => unit.Data).ToList();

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
            
            CombatManager = new CombatManager(currentEncounterData, _globalUnitTurnPriority, PredictedTurnsPerUnit);
        }

        private void Start()
        {
            SetupBehaviors();
        }

        private void OnDestroy()
        {
            CombatManager?.Dispose();
        }

        private void SetupBehaviors()
        {
            foreach (Tile tile in CombatManager.Tiles.Values)
            {
                if (!CubeTileCoordinates.TryGetTileIndex(tile.CubeCoordinates, out int tileIndex))
                    continue;
                
                TileBehavior tileBehavior = _tileBehaviors[tileIndex];
                tileBehavior.Init(tile);

                for (int unitIndex = 0; unitIndex < tile.Units.Count; unitIndex++)
                {
                    Unit unit = tile.Units[unitIndex];
                    
                    UnitBehavior prefab = unit.Data.Prefab;
                    if (prefab == null)
                    {
                        Debug.LogWarning($"Unit {unit.Data.name} is missing UnitBehavior Prefab");
                        continue;
                    }

                    Vector3 spawnPosition = tileBehavior.UnitSpawnPoints[unitIndex].position;
                    UnitBehavior spawnedUnit = Instantiate(prefab, spawnPosition, Quaternion.LookRotation(-spawnPosition, Vector3.up));
                    spawnedUnit.transform.SetParent(tileBehavior.transform);
                    
                    _unitBehaviors.Add(spawnedUnit);
                    spawnedUnit.Init(unit);
                }
            }
        }
        
        [Button("Start Battle")]
        public void StartBattle()
        {
            CombatManager?.StartBattle();
        }
    }
}
