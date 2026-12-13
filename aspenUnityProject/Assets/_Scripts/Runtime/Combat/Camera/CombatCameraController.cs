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

namespace _Scripts.Runtime.Combat.Camera
{
    /// <summary>
    /// Reads combat state to choose a view without adding camera logic to combat systems.
    /// </summary>
    public class CombatCameraController : CombatPresenter
    {
        [SerializeField, Required] private CombatCameraRig _combatCameraRig;

        private protected override void SubscribeToEvents()
        {
            _combatManagerBehavior.StateMachine.OnStateChanged += OnBehaviorStateChanged;
            _combatManagerBehavior.ExamineSelectionState.OnExamineStateChanged += OnExamineStateChanged;
            _combatManager.StateMachine.OnStateChanged += OnCombatStateChanged;

            OnBehaviorStateChanged(_combatManagerBehavior.StateMachine.CurrentState);
        }

        private protected override void UnsubscribeToEvents()
        {
            _combatManagerBehavior.StateMachine.OnStateChanged -= OnBehaviorStateChanged;
            _combatManagerBehavior.ExamineSelectionState.OnExamineStateChanged -= OnExamineStateChanged;
            _combatManager.StateMachine.OnStateChanged -= OnCombatStateChanged;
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
            if (_combatManager.IsBattleOver)
                return;

            if (state is UnitActionState action &&
                _combatManagerBehavior.UnitBehaviors.TryGetValue(action.Unit, out UnitBehavior unitBehavior))
            {
                if (action is PlayUnitPresentationState)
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
