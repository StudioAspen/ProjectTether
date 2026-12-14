using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.CombatStates
{
    public abstract class CombatState : State<CombatManager>
    {
        private protected CombatState(StateMachine<CombatManager> stateMachine, CombatManager context) : base(stateMachine, context)
        {
        }

        private protected void Complete()
        {
            _context.ChangeToNextState(this);
        }

        public override void Enter() { }
        public override void Exit() { }
        public sealed override void Update() { }
    }
}
