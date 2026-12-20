using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States
{
    public class ProcessReactionsState : CombatState
    {
        private readonly List<UnitDeathState> _deaths = new();
        private readonly List<UnitDodgeState> _dodges = new();
        private readonly List<UnitActionState> _reactions = new();
        private readonly HashSet<object> _queuedReactionKeys = new();
        
        public ProcessReactionsState(StateMachine<CombatManager> stateMachine, CombatManager context) : base(stateMachine, context)
        {
            
        }

        public override void Enter()
        {
            // React to the deaths first
            if (_deaths.Count > 0)
            {
                _context.PushState(this);
                _context.PushState(new CompositeState(_stateMachine, _context, _deaths));
                _deaths.Clear();
                Complete();
                return;
            }
            
            // React to the dodges next
            // Dead units no longer have a presentation to complete their dodge.
            _dodges.RemoveAll(dodge => !dodge.CanPerform());
            if (_dodges.Count > 0)
            {
                _context.PushState(this);
                _context.PushState(new CompositeState(_stateMachine, _context, _dodges));
                _dodges.Clear();
                Complete();
                return;
            }

            List<UnitActionState> orderedReactions = _reactions
                .OrderByDescending(reaction => reaction.Unit.Stats[Stat.SPE].GetFloatValue())
                .ThenBy(reaction => reaction.Unit, _context.TurnQueue.UnitComparer)
                .ToList();
            
            _reactions.Clear();
            _queuedReactionKeys.Clear();
            
            // Push our reactions in reverse order (depth first processing), which handles chain reactions
            for (int i = orderedReactions.Count - 1; i >= 0; i--)
                _context.PushState(orderedReactions[i]);
            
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

            if (reaction is UnitDodgeState dodge)
            {
                _dodges.Add(dodge);
                return;
            }
            
            _reactions.Add(reaction);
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
