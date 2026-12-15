using _Scripts.Runtime.Combat.Behavior_States;
using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Combat_States.Ability;
using _Scripts.Runtime.Combat.Combat_States.Animations;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Camera
{
    /// <summary>
    /// Reads combat state to choose a view without adding camera logic to combat systems.
    /// </summary>
    public class CombatCameraController : CombatPresenter
    {
        [SerializeField, Required] private CombatCameraRig _combatCameraRig;

        private ExecuteAbilityState _observedExecution;

        private protected override void SubscribeToEvents()
        {
            _combatManagerBehavior.StateMachine.OnStateChanged += OnBehaviorStateChanged;
            _combatManagerBehavior.ExamineSelectionState.OnExamineStateChanged += OnExamineStateChanged;
            _combatManager.StateMachine.OnStateChanged += OnCombatStateChanged;

            OnBehaviorStateChanged(_combatManagerBehavior.StateMachine.CurrentState);
            OnCombatStateChanged(_combatManager.StateMachine.CurrentState);
        }

        private protected override void UnsubscribeToEvents()
        {
            _combatManagerBehavior.StateMachine.OnStateChanged -= OnBehaviorStateChanged;
            _combatManagerBehavior.ExamineSelectionState.OnExamineStateChanged -= OnExamineStateChanged;
            _combatManager.StateMachine.OnStateChanged -= OnCombatStateChanged;
            ObserveExecution(null);
        }

        private void OnBehaviorStateChanged(State<CombatManagerBehavior> newState)
        {
            if (newState is BattleOverState)
            {
                ObserveExecution(null);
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
        
        private void OnExamineStateChanged((bool isExamining, Tile selectedTile) examination)
        {
            if (examination.isExamining)
            {
                if(_combatManagerBehavior.TileBehaviors.TryGetValue(examination.selectedTile, out TileBehavior tileBehavior))
                    _combatCameraRig.ChangeState(CombatCameraRig.State.Tile, tileBehavior.transform);
            }
            else
            {
                _combatCameraRig.ChangeState(CombatCameraRig.State.BirdsEye);
            }
        }
        
        private void OnCombatStateChanged(State<CombatManager> state)
        {
            if (_combatManager.IsStopped)
            {
                ObserveExecution(null);
                return;
            }

            if (state is UnitActionState action &&
                _combatManagerBehavior.UnitBehaviors.TryGetValue(action.Unit, out UnitBehavior unitBehavior))
            {
                if (action is PlayUnitPresentationState)
                    _combatCameraRig.ChangeState(CombatCameraRig.State.Tile, unitBehavior.TileBehavior.transform);
                else
                    _combatCameraRig.ChangeState(CombatCameraRig.State.FollowUnit, unitBehavior.transform);
            }

            ObserveExecution(state as ExecuteAbilityState);
        }

        private void ObserveExecution(ExecuteAbilityState execution)
        {
            if (!ReferenceEquals(_observedExecution, execution))
            {
                if (_observedExecution != null)
                    _observedExecution.OnResolving -= OnAbilityResolving;

                _observedExecution = execution;

                if (_observedExecution != null)
                    _observedExecution.OnResolving += OnAbilityResolving;
            }

            // Animation playback can finish before this presenter receives the state notification.
            if (execution != null && execution.HasStartedResolving)
                OnAbilityResolving(execution);
        }

        private void OnAbilityResolving(ExecuteAbilityState execution)
        {
            if (!ReferenceEquals(_observedExecution, execution) ||
                _combatManager.IsStopped ||
                execution.State == ExecuteAbilityState.ExecutionState.Cancelled)
                return;

            if (_combatManagerBehavior.TileBehaviors.TryGetValue(execution.Tile, out TileBehavior tileBehavior))
                _combatCameraRig.ChangeState(CombatCameraRig.State.Tile, tileBehavior.transform);
        }
    }
}
