using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.CombatStates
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
    }
}
