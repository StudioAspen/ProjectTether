using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Behavior_States;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Threat_Tracker;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Confirmation;
using _Scripts.Runtime.Managers;
using _Scripts.Runtime.Persistent_Data;
using _Scripts.Runtime.State_Machine;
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
        [SerializeField, Required] private GlobalThreatValuesSO _globalThreatValues;
        [SerializeField, Required] private GlobalSuitConstantsSO _globalSuitConstants;
        
        [field: SerializeField, Min(5), InfoBox("Must be greater than the intended display queue size")] 
        public int PredictedTurnsPerUnit { get; private set; } = 10;
        
        public StateMachine<CombatManagerBehavior> StateMachine { get; private set; }
        public AIBehaviorState AIBehaviorState { get; private set; }
        public ActionSelectionState ActionSelectionState { get; private set; }
        public ObserveState ObserveState { get; private set; }
        public MoveSelectionState MoveSelectionState { get; private set; }
        public AttackSelectionState AttackSelectionState { get; private set; }
        public ExamineSelectionState ExamineSelectionState { get; private set; }
        public AbilitySelectionState AbilitySelectionState { get; private set; }
        public BattleOverState BattleOverState { get; private set; }
        
        [Header("Scene Setup")]
        [SerializeField] private List<TileBehavior> _tileBehaviors = new();
        private Dictionary<Tile, TileBehavior> _tileBehaviorsDictionary = new();
        public IReadOnlyDictionary<Tile, TileBehavior> TileBehaviors => _tileBehaviorsDictionary;
        private Dictionary<Unit, UnitBehavior> _unitBehaviorsDictionary = new();
        public IReadOnlyDictionary<Unit, UnitBehavior> UnitBehaviors => _unitBehaviorsDictionary;
        
        [field: Header("Config")]
        [field: SerializeField] public float UnitMoveDuration { get; private set; } = 1f;
        [field: SerializeField] public float UnitRotateDuration { get; private set; } = 0.2f;
        [field: SerializeField] public Color SelectableTileColor { get; private set; } = Color.green;
        [field: SerializeField] public Color NotSelectableTileColor { get; private set; } = Color.red;
        [field: SerializeField] public Color SelectedTileColor { get; private set; } = Color.blue;

        [Header("Debug")]
        [ShowInInspector] private string _currentStateName => StateMachine == null ? "None" : StateMachine.CurrentState.GetType().Name;

        private void Awake()
        {
            EncounterDataSO currentEncounterData = GameSession.Instance.CurrentEncounterData;
            if (currentEncounterData == null)
            {
                currentEncounterData = _fallbackEncounterData;
                if (currentEncounterData != null)
                    Debug.LogWarning($"No current EncounterData in GameSession, falling back to {currentEncounterData.name} data.");
            }

            if (currentEncounterData == null)
            {
                Debug.LogError("Cannot start combat: no current EncounterData in GameSession and no fallback EncounterData.", this);
                enabled = false;
                return;
            }

            if (!currentEncounterData.ValidateUnitPrefabs())
            {
                enabled = false;
                return;
            }
            
            CombatManager = new CombatManager(
                currentEncounterData, 
                _globalTierMultipliers,
                _globalAffinityMultipliers,
                _globalDamageCalculationConstants,
                _globalUnitTurnPriority, 
                PredictedTurnsPerUnit,
                _globalThreatValues,
                _globalSuitConstants);

            SetupStateMachine();
            SetupBehaviors();
        }

        private void Start()
        {
            StartBattle();
        }

        private void OnEnable()
        {
            SubscribeToCombatEvents();
        }

        private void OnDisable()
        {
            CombatManager?.ActionRunner.Cancel();
            UnsubscribeFromCombatEvents();
        }

        private void OnDestroy()
        {
            StateMachine?.Dispose();
            CombatManager?.Dispose();
        }

        private void Update()
        {
            StateMachine?.Update();
        }

        private void SetupStateMachine()
        {
            StateMachine = new StateMachine<CombatManagerBehavior>(this);

            AIBehaviorState = new AIBehaviorState(StateMachine, this);
            ActionSelectionState = new ActionSelectionState(StateMachine, this);
            ObserveState = new ObserveState(StateMachine, this);
            MoveSelectionState = new MoveSelectionState(StateMachine, this);
            AttackSelectionState = new AttackSelectionState(StateMachine, this);
            ExamineSelectionState = new ExamineSelectionState(StateMachine, this);
            AbilitySelectionState = new AbilitySelectionState(StateMachine, this);
            BattleOverState = new BattleOverState(StateMachine, this);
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

            CombatManager.OnTurnStarted += OnTurnStarted;
            CombatManager.OnBattleEnded += OnBattleEnded;
            CombatManager.ActionRunner.OnActionStarted += OnActionStarted;
            CombatManager.ActionRunner.OnSequenceStarting += OnSequenceStarting;
            CombatManager.ActionRunner.OnSequenceCompleted += OnSequenceCompleted;
        }

        private void UnsubscribeFromCombatEvents()
        {
            if (CombatManager == null)
                return;
            
            CombatManager.OnTurnStarted -= OnTurnStarted;
            CombatManager.OnBattleEnded -= OnBattleEnded;
            CombatManager.ActionRunner.OnActionStarted -= OnActionStarted;
            CombatManager.ActionRunner.OnSequenceStarting -= OnSequenceStarting;
            CombatManager.ActionRunner.OnSequenceCompleted -= OnSequenceCompleted;
        }

        private void StartBattle()
        {
            if (CombatManager == null)
                return;
            
            CombatManager.UpdateBattleResult();
            if (CombatManager.IsBattleOver)
                return;
            
            CombatManager.StartNextTurn();
        }

        private void OnBattleEnded(BattleResult result)
        {
            StateMachine.ChangeState(BattleOverState);
            
            if (result == BattleResult.Win)
                OnWin();
            else if (result == BattleResult.Lose)
                OnLose();
        }
        
        private void OnTurnStarted(Unit unit)
        {
            RouteCurrentTurn();
        }

        private void RouteCurrentTurn()
        {
            if (CombatManager == null || CombatManager.IsBattleOver || !CombatManager.ActionRunner.IsReadyForNewSequence)
                return;
            
            Unit unit = CombatManager.CurrentTurnUnit;
            if (unit == null)
                return;
            
            if(unit.Data.IsPlayerControlled)
                StateMachine.ChangeState(ActionSelectionState, true);
            else
                StateMachine.ChangeState(AIBehaviorState, true);
        }
        
        private void OnActionStarted(CombatAction action)
        {
            if (!action.IsUnitAction ||
                !_unitBehaviorsDictionary.TryGetValue(action.Unit, out UnitBehavior unitBehavior) ||
                unitBehavior == null || !unitBehavior.isActiveAndEnabled)
                return;
            
            if (action is MoveAction moveAction)
                unitBehavior.OnMoveActionStarted(moveAction);
            else if (action is BasicAttackAction basicAttackAction)
                unitBehavior.OnBasicAttackActionStarted(basicAttackAction);
            else if (action is DefendAction defendAction)
                unitBehavior.OnDefendActionStarted(defendAction);
            else if (action is AbilityAction abilityAction)
                unitBehavior.OnAbilityActionStarted(abilityAction);
        }

        private void OnSequenceStarting(CombatAction action)
        {
            StateMachine.ChangeState(ObserveState);
        }

        private void OnSequenceCompleted(CombatAction action)
        {
            if (StateMachine.CurrentState == BattleOverState)
                return;
            
            // Turn-ending sequences are routed by OnTurnStarted after the entire queue drains.
            if (!action.EndsTurn && ReferenceEquals(CombatManager.CurrentTurnUnit, action.Unit))
                RouteCurrentTurn();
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
            GameManager.Instance.LoadScene(GameManager.Instance.OverworldScene.Name, GameManager.State.Overworld);
        }
    }
}
