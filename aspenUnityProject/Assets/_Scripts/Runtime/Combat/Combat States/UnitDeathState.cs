using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States
{
    public class UnitDeathState : UnitActionState
    {
        public UnitDeathState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit) : base(stateMachine, context, unit)
        {
            
        }

        public override bool CanPerform()
        {
            return Unit.Health.IsDead;
        }
        
        public void CompleteDeathPresentation()
        {
            Complete();
        }
    }
}