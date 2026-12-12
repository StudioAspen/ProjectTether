using System;
using _Scripts.Runtime.Combat.Behavior_States;
using _Scripts.Runtime.Combat.CombatStates;
using _Scripts.Runtime.Combat.CombatStates.Ability;
using _Scripts.Runtime.Combat.CombatStates.Animations;
using _Scripts.Runtime.Combat.CombatStates.Basic_Attack;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    /// <summary>
    /// Reads combat state to choose a view without adding camera logic to combat systems.
    /// </summary>
    public class CombatCameraController : MonoBehaviour
    {
        private CombatManagerBehavior _combatManagerBehavior;
        [SerializeField, Required] private CombatCameraRig _combatCameraRig;

        private CombatManager _combatManager;
        private StateMachine<CombatManagerBehavior> _behaviorStateMachine;
        
        private bool _isSubscribedToCombatEvents;

        private void Awake()
        {
            _combatManagerBehavior = FindAnyObjectByType<CombatManagerBehavior>();
        }

        private void Start()
        {
            SubscribeToCombatEvents();
        }

        private void OnEnable()
        {
            SubscribeToCombatEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromCombatEvents();
        }

        private void SubscribeToCombatEvents()
        {
            if (_isSubscribedToCombatEvents)
                return;

            _combatManager = _combatManagerBehavior.CombatManager;
            if (_combatManager == null)
                return;
            
            _behaviorStateMachine = _combatManagerBehavior.StateMachine;
            if (_behaviorStateMachine == null)
                return;
            
            _behaviorStateMachine.OnStateChanged += OnBehaviorStateChanged;
            OnBehaviorStateChanged(_behaviorStateMachine.CurrentState);
            
            _combatManagerBehavior.ExamineSelectionState.OnExamineStateChanged += OnExamineStateChanged;

            _combatManager.StateMachine.OnStateChanged += OnCombatStateChanged;
            
            _isSubscribedToCombatEvents = true;
        }

        private void UnsubscribeFromCombatEvents()
        {
            if (!_isSubscribedToCombatEvents)
                return;
            
            if (_combatManager == null)
                return;
            
            if (_behaviorStateMachine == null)
                return;
            
            _behaviorStateMachine.OnStateChanged -= OnBehaviorStateChanged;
            
            _combatManagerBehavior.ExamineSelectionState.OnExamineStateChanged -= OnExamineStateChanged;
            
            _combatManager.StateMachine.OnStateChanged -= OnCombatStateChanged;
            
            _isSubscribedToCombatEvents = false;
        }

        private void OnBehaviorStateChanged(State<CombatManagerBehavior> newState)
        {
            if (newState is BattleOverState)
            {
                _combatCameraRig.ChangeState(CombatCameraRig.State.BirdsEye);
                return;
            }

            if (newState is ActionSelectionState)
            {
                if(_combatManagerBehavior.UnitBehaviors.TryGetValue(_combatManager.CurrentTurnUnit, out UnitBehavior unitBehavior))
                    _combatCameraRig.ChangeState(CombatCameraRig.State.FollowUnit, unitBehavior.transform);
                else
                    _combatCameraRig.ChangeState(CombatCameraRig.State.BirdsEye);
                return;
            }
            
            if (newState is TileSelectionState)
            {
                _combatCameraRig.ChangeState(CombatCameraRig.State.BirdsEye);
                return;
            }
        }
        
        private void OnExamineStateChanged(bool isExamining, Tile tile)
        {
            if (isExamining)
            {
                if(_combatManagerBehavior.TileBehaviors.TryGetValue(tile, out TileBehavior tileBehavior))
                    _combatCameraRig.ChangeState(CombatCameraRig.State.Tile, tileBehavior.transform);
            }
            else
            {
                _combatCameraRig.ChangeState(CombatCameraRig.State.BirdsEye);
            }
        }
        
        private void OnCombatStateChanged(State<CombatManager> state)
        {
            if (_combatManager.IsBattleOver)
                return;

            if (state is UnitActionState action &&
                _combatManagerBehavior.UnitBehaviors.TryGetValue(action.Unit, out UnitBehavior unitBehavior))
            {
                if (action is PlayUnitAnimationState)
                    _combatCameraRig.ChangeState(CombatCameraRig.State.Tile, unitBehavior.TileBehavior.transform);
                else
                    _combatCameraRig.ChangeState(CombatCameraRig.State.FollowUnit, unitBehavior.transform);
            }

            Tile target = state switch
            {
                ResolveUnitBasicAttackState attack => attack.Tile,
                ResolveUnitCastAbilityState ability => ability.Tile,
                _ => null
            };
            if (target != null && _combatManagerBehavior.TileBehaviors.TryGetValue(target, out TileBehavior tileBehavior))
                _combatCameraRig.ChangeState(CombatCameraRig.State.Tile, tileBehavior.transform);
        }
    }
}
