using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States
{
    public class ProcessReactionsState : CombatState
    {
        private readonly List<UnitDeathState> _deaths = new();
        private readonly Queue<UnitActionState> _reactions = new();
        private readonly HashSet<object> _queuedReactionKeys = new();
        
        public ProcessReactionsState(StateMachine<CombatManager> stateMachine, CombatManager context) : base(stateMachine, context)
        {
            
        }

        public override void Enter()
        {
            // React to the deaths first, then resume processing reactions
            if (_deaths.Count > 0)
            {
                _context.PushState(this);
                _context.PushState(new CompositeState(_stateMachine, _context, _deaths));
                _deaths.Clear();
                Complete();
                return;
            }

            // Turn our queue into a list so we can iterate with indices
            // Push our reactions in reverse order (depth first processing)
            // Handles chain reactions
            List<UnitActionState> reactionsList = _reactions.ToList();
            for (int i = reactionsList.Count - 1; i >= 0; i--)
                _context.PushState(reactionsList[i]);
            
            _reactions.Clear();
            _queuedReactionKeys.Clear();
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

        public void QueueReactionOnce(object deduplicationKey, UnitActionState reaction)
        {
            if (reaction == null)
                return;

            if (!_queuedReactionKeys.Add(deduplicationKey))
                return;
            
            QueueReaction(reaction);
        }
    }
}