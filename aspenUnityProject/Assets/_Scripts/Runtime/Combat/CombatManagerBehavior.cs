using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Behavior_States;
using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Presentation;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Confirmation;
using _Scripts.Runtime.Managers;
using _Scripts.Runtime.Persistent_Data;
using _Scripts.Runtime.State_Machine;
using Sirenix.OdinInspector;
using Unity.Cinemachine;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public class CombatManagerBehavior : MonoBehaviour
    {
        public CombatManager CombatManager { get; private set; }
        
        [field: SerializeField, Required] public GlobalConfigSO GlobalConfig { get; private set; }
        [field: SerializeField, Required] public ImpactPresentationConfigSO ImpactPresentationConfig { get; private set; }
        
        public StateMachine<CombatManagerBehavior> StateMachine { get; private set; }
        public AIBehaviorState AIBehaviorState { get; private set; }
        public ActionSelectionState ActionSelectionState { get; private set; }
        public ObserveState ObserveState { get; private set; }
        public MoveSelectionState MoveSelectionState { get; private set; }
        public ExamineSelectionState ExamineSelectionState { get; private set; }
        public AbilitySelectionState AbilitySelectionState { get; private set; }
        public BattleOverState BattleOverState { get; private set; }
        
        [Header("Scene Setup")]
        [SerializeField] private List<TileBehavior> _tileBehaviors = new();
        private Dictionary<Tile, TileBehavior> _tileBehaviorsDictionary = new();
        public IReadOnlyDictionary<Tile, TileBehavior> TileBehaviors => _tileBehaviorsDictionary;
        private Dictionary<Unit, UnitBehavior> _unitBehaviorsDictionary = new();
        public IReadOnlyDictionary<Unit, UnitBehavior> UnitBehaviors => _unitBehaviorsDictionary;
        [field: SerializeField, Required] public CinemachineImpulseSource CameraImpulseSource { get; private set; }
        
        [field: Header("Config")]
        [field: SerializeField] public float UnitMoveDuration { get; private set; } = 1f;
        [field: SerializeField] public float UnitRotateDuration { get; private set; } = 0.2f;

        [Header("Debug")]
        [SerializeField, Min(0)] private int _historySize = 25;
        [ShowInInspector, ReadOnly] private List<string> _combatStateStack => CombatManager == null ? new List<string>() : CombatManager.StateStack.Select(state => state.GetType().Name).ToList();
        [ShowInInspector, ReadOnly] private readonly List<string> _combatStateHistory = new();
        private int _combatStateHistoryCount;
        [ShowInInspector] private string _currentStateName => StateMachine?.CurrentState?.GetType().Name ?? "None";

        private void Awake()
        {
            EncounterDataSO currentEncounterData = GameSession.Instance.CurrentEncounterData;
            if (currentEncounterData == null)
            {
                currentEncounterData = GlobalConfig.FallbackEncounterData;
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
            
            CombatManager = new CombatManager(currentEncounterData, GlobalConfig);

            SetupStateMachine();
            SetupBehaviors();
        }

        private void Start()
        {
            InitPresenters();
            StartBattle();
        }

        private void OnEnable()
        {
            SubscribeToCombatEvents();
        }

        private void OnDisable()
        {
            CombatManager?.CancelCombat();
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
            ExamineSelectionState = new ExamineSelectionState(StateMachine, this);
            AbilitySelectionState = new AbilitySelectionState(StateMachine, this);
            BattleOverState = new BattleOverState(StateMachine, this);
        }
        
        private void SetupBehaviors()
        {
            foreach (Tile tile in CombatManager.Tiles.Values)
            {
                if (!CombatHexGrid.TryGetTileIndex(tile.CubeCoordinates, out int tileIndex))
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
                    spawnedUnit.Init(unit, this, tileBehavior);
                    tileBehavior.FillUnitSpawnPoint(spawnPoint, spawnedUnit);
                }
            }
        }

        private void InitPresenters()
        {
            var presenters = FindObjectsByType<CombatPresenter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var presenter in presenters)
                presenter.Init(this);
        }

        private void SubscribeToCombatEvents()
        {
            if (CombatManager == null)
                return;

            CombatManager.StateMachine.OnStateChanged += OnCombatStateChanged;
            CombatManager.OnBattleEnded += OnBattleEnded;
        }

        private void UnsubscribeFromCombatEvents()
        {
            if (CombatManager == null)
                return;
            
            CombatManager.StateMachine.OnStateChanged -= OnCombatStateChanged;
            CombatManager.OnBattleEnded -= OnBattleEnded;
        }

        private void StartBattle()
        {
            if (CombatManager == null)
                return;
            
            CombatManager.StartCombat();
        }

        private void OnBattleEnded(BattleResult result)
        {
            StateMachine.ChangeState(BattleOverState);
            
            if (result == BattleResult.Win)
                OnWin();
            else if (result == BattleResult.Lose)
                OnLose();
        }
        
        private void OnCombatStateChanged(State<CombatManager> state)
        {
            TrackDebugCombatStateHistory(state);

            if (CombatManager.IsBattleOver)
                return;

            if (state is UnitActionState action && !_unitBehaviorsDictionary.TryGetValue(action.Unit, out UnitBehavior unitBehavior))
            {
                if (action is ExecuteAbilityState ability)
                    ability.CompleteCastPresentation();
                else
                    CombatManager.CompleteState(action);
            }

            if (state is PickActionState pickAction)
            {
                if (pickAction.Unit.Data.IsPlayerControlled)
                    StateMachine.ChangeState(ActionSelectionState, true);
                else
                    StateMachine.ChangeState(AIBehaviorState, true);
            }
            else
                StateMachine.ChangeState(ObserveState);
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
        
        private void TrackDebugCombatStateHistory(State<CombatManager> newState)
        {
            _combatStateHistory.Insert(0, $"{++_combatStateHistoryCount}: {newState.GetType().Name}");
            
            _historySize = Mathf.Max(0, _historySize);
            if (_combatStateHistory.Count > _historySize)
                _combatStateHistory.RemoveRange(_historySize, _combatStateHistory.Count - _historySize);
        }
    }
}
