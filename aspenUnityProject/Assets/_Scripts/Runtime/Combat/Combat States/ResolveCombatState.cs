using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States
{
    public abstract class ResolveCombatState : CombatState
    {
        private protected ResolveCombatState(StateMachine<CombatManager> stateMachine, CombatManager context)
            : base(stateMachine, context) { }

        public override void Enter()
        {
            ApplyEffects();
            Complete();
        }

        private protected abstract void ApplyEffects();

        /// <summary>
        /// Queues matching resolution types together, or applies immediately without an active state.
        /// </summary>
        public static void Queue<TState>(TState state) where TState : ResolveCombatState
        {
            CombatManager combatManager = state._context;
            if (combatManager.IsStopped)
                return;

            if (combatManager.StateMachine.CurrentState == null)
            {
                state.ApplyEffects();
                return;
            }

            CompositeState.Queue(combatManager, state);
        }
    }
}
