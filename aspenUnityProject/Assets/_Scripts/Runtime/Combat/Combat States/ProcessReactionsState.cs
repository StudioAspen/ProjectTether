using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States
{
    public class ProcessReactionsState : CombatState
    {
        public ProcessReactionsState(StateMachine<CombatManager> stateMachine, CombatManager context) : base(stateMachine, context)
        {
        }
        
        
    }
}