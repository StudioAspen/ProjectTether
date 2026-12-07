using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Confirmation;
using _Scripts.Runtime.Managers;
using _Scripts.Runtime.Persistent_Data;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public class CombatManagerBehavior : MonoBehaviour
    {
        public CombatManager CombatManager { get; private set; }
        
        [SerializeField, Required] private GlobalTierMultipliersSO _globalTierMultipliers;
        [SerializeField, Required] private GlobalAffinityMultipliersSO _globalAffinityMultipliers;
        [SerializeField, Required] private GlobalDamageCalculationConstantsSO _globalDamageCalculationConstants;
        [SerializeField, Required] private GlobalUnitTurnPrioritySO _globalUnitTurnPriority;
        [SerializeField, Required] private EncounterDataSO _fallbackEncounterData;
        
        [field: SerializeField, Min(5), InfoBox("Must be greater than the intended display queue size")] 
        public int PredictedTurnsPerUnit { get; private set; } = 10;
        
        [Header("Scene Setup")]
        [SerializeField] private List<TileBehavior> _tileBehaviors = new();
        private Dictionary<Tile, TileBehavior> _tileBehaviorsDictionary = new();
        public IReadOnlyDictionary<Tile, TileBehavior> TileBehaviors => _tileBehaviorsDictionary;
        private Dictionary<Unit, UnitBehavior> _unitBehaviorsDictionary = new();
        public IReadOnlyDictionary<Unit, UnitBehavior> UnitBehaviors => _unitBehaviorsDictionary;
        
        [field: Header("Config")]
        [field: SerializeField] public float UnitMoveDuration { get; private set; } = 1f;
        [field: SerializeField] public float UnitRotateDuration { get; private set; } = 0.2f;
        
        [Header("Debug")]
        [ShowInInspector] private UnitDataSO _currentTurnUnitData => CombatManager?.CurrentTurnUnit?.Data;
        [ShowInInspector] private Dictionary<Stat, BuffableFloat> _currentTurnUnitStats =>
            CombatManager?.CurrentTurnUnit != null
                ? new Dictionary<Stat, BuffableFloat>(CombatManager.CurrentTurnUnit.Stats)
                : new();
        [ShowInInspector] private List<UnitDataSO> _debugQueue => CombatManager?.TurnQueue.UnitQueue.Take(PredictedTurnsPerUnit).Select(unit => unit.Data).ToList();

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
            
            CombatManager = new CombatManager(
                currentEncounterData, 
                _globalTierMultipliers,
                _globalAffinityMultipliers,
                _globalDamageCalculationConstants,
                _globalUnitTurnPriority, 
                PredictedTurnsPerUnit);
        }

        private void Start()
        {
            SetupBehaviors();
        }

        private void OnEnable()
        {
            SubscribeToCombatEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromCombatEvents();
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
                _tileBehaviorsDictionary.Add(tile, tileBehavior);
                tileBehavior.Init(tile, this);

                for (int unitIndex = 0; unitIndex < tile.Units.Count; unitIndex++)
                {
                    Unit unit = tile.Units[unitIndex];
                    
                    UnitBehavior prefab = unit.Data.Prefab;
                    if (prefab == null)
                    {
                        Debug.LogWarning($"Unit {unit.Data.name} is missing UnitBehavior Prefab");
                        continue;
                    }

                    Transform spawnPoint = tileBehavior.GetAvailableUnitSpawnPoint();
                    
                    UnitBehavior spawnedUnit = Instantiate(prefab, spawnPoint.position, Quaternion.LookRotation(-spawnPoint.position, Vector3.up));
                    spawnedUnit.transform.SetParent(tileBehavior.transform);
                    
                    _unitBehaviorsDictionary.Add(unit, spawnedUnit);
                    spawnedUnit.Init(unit, tileBehavior);
                    tileBehavior.FillUnitSpawnPoint(spawnPoint, spawnedUnit);
                }
            }
        }

        private void SubscribeToCombatEvents()
        {
            if (CombatManager == null)
                return;

            CombatManager.OnActionStarted += OnActionStarted;
        }

        private void UnsubscribeFromCombatEvents()
        {
            if (CombatManager == null)
                return;
            
            CombatManager.OnActionStarted -= OnActionStarted;
        }

        private void OnActionStarted(CombatAction action)
        {
            if (!_unitBehaviorsDictionary.TryGetValue(action.Unit, out UnitBehavior unitBehavior))
                return;
            
            if (action is MoveAction moveAction)
            {
                unitBehavior.OnMoveActionStarted(moveAction);
            }
            else if (action is BasicAttackAction basicAttackAction)
            {
                unitBehavior.OnBasicAttackActionStarted(basicAttackAction);
            }
        }

        public void CheckBattleStatus()
        {
            if (CombatManager == null)
                return;

            if (!CombatManager.HasActiveUnitsOfFaction(Faction.Enemy))
                OnWin();
            else if (!CombatManager.HasActiveUnitsOfFaction(Faction.Ally))
                OnLose();
        }

        private void OnWin()
        {
            GameSession.Instance.MarkCurrentOverworldEnemyDefeated();
            
            ConfirmationMenuManager.Instance.ShowConfirmation(
                "You win! Return to overworld?",
                "Yes",
                "Yes",
                ExitCombat,
                ExitCombat
                );
        }

        private void OnLose()
        {
            ConfirmationMenuManager.Instance.ShowConfirmation(
                "You lose! Return to overworld?",
                "Yes",
                "Yes",
                ExitCombat,
                ExitCombat
            );
        }

        private void ExitCombat()
        {
            GameManager.Instance.ChangeGameState(GameManager.State.Overworld);
            GameManager.ChangeScene(GameManager.Instance.OverworldScene.Name);
        }

        [Button("Start Next Turn", ButtonSizes.Large), EnableIf("@!CombatManager?.IsPendingAction")]
        public void StartNextTurn()
        {
            CombatManager?.StartNextTurn();
        }

        [Button("End Current Turn", ButtonSizes.Large), EnableIf("@CombatManager?.CurrentTurnUnit != null && !CombatManager?.IsPendingAction")]
        public void EndCurrentTurn()
        {
            CombatManager?.EndCurrentTurn();
        }

        [Button("Move Current Unit"), EnableIf("@CombatManager?.CurrentTurnUnit != null && !CombatManager?.IsPendingAction && CombatManager?.CurrentTurnUnit?.CanMove")]
        public void MoveCurrentUnit(CubeCoordinateDirections direction)
        {
            Unit currentUnit = CombatManager?.CurrentTurnUnit;
            if (currentUnit == null)
            {
                Debug.LogWarning($"Current turn unit is null");
                return;
            }
            
            Vector3Int targetTileCoordinates = currentUnit.Tile.CubeCoordinates + direction.Vector();
            if (!CombatManager.Tiles.TryGetValue(targetTileCoordinates, out Tile targetTile))
            {
                Debug.LogWarning($"Move target tile coordinate is null");
                return;
            }
            
            CombatManager.StartAction(new MoveAction(CombatManager, CombatManager.CurrentTurnUnit, targetTile));
        }

        [Button("Basic Attack Tile With Current Unit"), EnableIf("@CombatManager?.CurrentTurnUnit != null && !CombatManager?.IsPendingAction")]
        public void BasicAttackTileWithCurrentUnit(int tileIndex)
        {
            Unit currentUnit = CombatManager?.CurrentTurnUnit;
            if (currentUnit == null)
            {
                Debug.LogWarning($"Current turn unit is null");
                return;
            }
            
            Vector3Int tileCoordinates = CubeTileCoordinates.GetCoordinate(tileIndex);
            if (!CombatManager.Tiles.TryGetValue(tileCoordinates, out Tile targetTile))
            {
                Debug.LogWarning($"Move target tile at index {tileIndex} is null");
                return;
            }
            
            CombatManager.StartAction(new BasicAttackAction(CombatManager, currentUnit, targetTile));
        }
    }
}
