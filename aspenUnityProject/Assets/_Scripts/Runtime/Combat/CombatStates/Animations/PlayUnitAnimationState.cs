using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.CombatStates.Animations
{
    public abstract class PlayUnitAnimationState : UnitActionState
    {
        private protected PlayUnitAnimationState(StateMachine<CombatManager> stateMachine, CombatManager context,
            Unit unit) : base(stateMachine, context, unit)
        {
        }

        public override bool CanPerform()
        {
            return !Unit.Health.IsDead;
        }
    }
}
