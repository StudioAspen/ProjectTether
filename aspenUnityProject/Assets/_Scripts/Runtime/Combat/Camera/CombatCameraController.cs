using _Scripts.Runtime.Combat.Behavior_States;
using _Scripts.Runtime.Combat.Combat_States;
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
                return;
            }
            
            _combatCameraRig.ChangeState(CombatCameraRig.State.BirdsEye);
        }
        
        private void OnCombatStateChanged(State<CombatManager> state)
        {
            if (_combatManager.IsStopped)
            {
                ObserveExecution(null);
                return;
            }

            ObserveExecution(state as ExecuteAbilityState);

            // Casting may finish before this subscriber runs, or while the camera is disabled.
            if (_observedExecution != null && _observedExecution.HasCompletedCastPresentation)
            {
                OnAbilityCastCompleted();
                return;
            }

            if (state is UnitActionState action)
            {
                if(_combatManagerBehavior.UnitBehaviors.TryGetValue(action.Unit, out UnitBehavior unitBehavior))
                    _combatCameraRig.ChangeState(CombatCameraRig.State.FollowUnit, unitBehavior.transform);
            }
        }

        private void ObserveExecution(ExecuteAbilityState execution)
        {
            if (ReferenceEquals(_observedExecution, execution))
                return;

            if (_observedExecution != null)
                _observedExecution.OnCastCompleted -= OnAbilityCastCompleted;

            _observedExecution = execution;

            if (_observedExecution != null)
                _observedExecution.OnCastCompleted += OnAbilityCastCompleted;
        }

        private void OnAbilityCastCompleted()
        {
            if (_observedExecution == null || !_observedExecution.HasCompletedCastPresentation)
                return;

            if(_combatManagerBehavior.TileBehaviors.TryGetValue(_observedExecution.Tile, out TileBehavior tileBehavior))
                _combatCameraRig.ChangeState(CombatCameraRig.State.Tile, tileBehavior.transform);
        }
    }
}
