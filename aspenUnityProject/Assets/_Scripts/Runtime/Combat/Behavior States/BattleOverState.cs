using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class BattleOverState : CombatManagerBehaviorState
    {
        public BattleOverState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }
    }
}
