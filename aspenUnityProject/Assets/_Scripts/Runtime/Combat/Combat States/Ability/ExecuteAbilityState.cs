using System;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.UI;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States.Ability
{
    public class ExecuteAbilityState : UnitActionState, ICombatLoggable
    {
        public enum ExecutionState
        {
            Created,
            Casting,
            Resolving,
            Completed,
            Cancelled
        }
        
        public readonly Tile Tile;
        public readonly Classes.Ability Ability;

        public ExecutionState State { get; private set; } = ExecutionState.Created;

        public bool HasStartedResolving { get; private set; }
        
        public event Action<ExecuteAbilityState> OnResolving = delegate { };
        
        public ExecuteAbilityState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit, Tile tile, Classes.Ability ability) : base(stateMachine, context, unit)
        {
            Tile = tile;
            Ability = ability;
        }

        public override void Enter()
        {
            _context.UpdateBattleResult();

            if (_context.IsStopped)
                return;

            if (!Classes.Ability.TryCommit(Unit, Tile, Ability))
            {
                State = ExecutionState.Completed;
                Complete();
                return;
            }

            State = ExecutionState.Casting;
        }

        public override bool CanPerform()
        {
            return State == ExecutionState.Casting;
        }

        public void CompleteCastPresentation()
        {
            if (_context.IsStopped || State != ExecutionState.Casting)
                return;

            State = ExecutionState.Resolving;
            HasStartedResolving = true;
            
            OnResolving?.Invoke(this);

            if (_context.IsStopped || State != ExecutionState.Resolving)
                return;
            
            Classes.Ability.ApplyCommittedEffects(Unit, Tile, Ability);
            
            if (_context.IsStopped || State != ExecutionState.Resolving)
                return;

            State = ExecutionState.Completed;
            Complete();
        }

        public override void Exit()
        {
            if (State != ExecutionState.Completed)
                State = ExecutionState.Cancelled;
        }
        
        public string GetLogMessage()
        {
            return $"{Unit.Data.DisplayName} used {Ability.DisplayName} on {Tile.GetDisplayName()}";
        }
    }
}
