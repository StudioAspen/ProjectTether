using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class ActionSelectionState : CombatManagerBehaviorState
    {
        private protected override bool UIInputEnabled => true;
        private protected override bool TileSelectInputEnabled => false;
        
        public ActionSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }
    }
}
