using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.CombatStates.Animations
{
    public class PlayUnitHealAnimationState : PlayUnitAnimationState
    {
        public PlayUnitHealAnimationState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit) : base(stateMachine, context, unit) { }

    }
}
