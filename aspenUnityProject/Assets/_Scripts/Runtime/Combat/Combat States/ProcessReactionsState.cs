using System.Collections.Generic;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States
{
    public class ProcessReactionsState : CombatState
    {
        private readonly List<UnitDeathState> _deaths = new();
        private readonly Queue<UnitActionState> _reactions = new();
        
        public ProcessReactionsState(StateMachine<CombatManager> stateMachine, CombatManager context) : base(stateMachine, context)
        {
            
        }

        public override void Enter()
        {
            // React to the deaths first
            if (_deaths.Count > 0)
            {
                _context.PushState(new CompositeState(_stateMachine, _context, _deaths));
                _deaths.Clear();
                Complete();
                return;
            }
            
            if (_reactions.TryDequeue(out UnitActionState unitActionState))
                _context.PushState(unitActionState);
            
            Complete();
        }

        public void QueueReaction(UnitActionState reaction)
        {
            if (reaction == null)
                return;

            if (reaction is UnitDeathState death)
            {
                _deaths.Add(death);
                return;
            }
            
            _reactions.Enqueue(reaction);
        }
    }
}