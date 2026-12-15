using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States
{
    public abstract class UnitActionState : CombatState
    {
        public readonly Unit Unit;

        private protected UnitActionState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit)
            : base(stateMachine, context)
        {
            Unit = unit;
        }

        public abstract bool CanPerform();
    }
}
