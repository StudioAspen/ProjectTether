using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States.Animations
{
    public class PlayUnitDeathPresentationState : PlayUnitPresentationState
    {
        public PlayUnitDeathPresentationState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit) : base(stateMachine, context, unit) { }

        public override bool CanPerform()
        {
            return Unit.Health.IsDead;
        }
    }
}
