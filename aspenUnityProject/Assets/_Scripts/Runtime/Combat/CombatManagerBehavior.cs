using System.Collections.Generic;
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
            
            CombatManager = new CombatManager(currentEncounterData);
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

        public CombatManager(EncounterDataSO encounterData)
        {
            _encounterData = encounterData;
            
            InitializeTiles();
        }

        private void InitializeTiles()
        {
            for (int tileIndex = 0; tileIndex < _encounterData.TileUnitLists.Count; tileIndex++)
            {
                EncounterDataSO.UnitListWrapper unitListWrapper = _encounterData.TileUnitLists[tileIndex];
                
                List<Unit> units = new();
                foreach (UnitDataSO unitData in unitListWrapper.Units)
                {
                    Unit newUnit = new Unit(unitData);
                    units.Add(newUnit);
                }

                Vector3Int cubeCoordinates = CubeTileCoordinates.GetCoordinate(tileIndex);
                Tile newTile = new Tile(cubeCoordinates, units);
                _tiles.Add(cubeCoordinates, newTile);
            }
        }

        public void StartBattle()
        {
            
        }
    }
}