using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States
{
    public abstract class CombatState : State<CombatManager>
    {
        private protected CombatState(StateMachine<CombatManager> stateMachine, CombatManager context) : base(stateMachine, context)
        {
        }

        public virtual bool TryCompleteChild(CombatState state)
        {
            return false;
        }
        
        private protected void Complete()
        {
            _context.CompleteState(this);
        }

        public override void Enter() { }
        public override void Exit() { }
        public sealed override void Update() { }
    }
}
