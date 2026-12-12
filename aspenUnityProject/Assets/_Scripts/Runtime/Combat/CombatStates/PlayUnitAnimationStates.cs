using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.CombatStates.Animations;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.CombatStates
{
    /// <summary>
    /// Starts all child states together and completes after the last child finishes.
    /// </summary>
    public class PlayUnitAnimationStates : CombatState
    {
        private readonly List<CombatState> _children;
        private readonly HashSet<CombatState> _completedChildren = new();
        private bool _active;
        private int _enteredCount;
        public IReadOnlyList<CombatState> Children => _children;

        public PlayUnitAnimationStates(StateMachine<CombatManager> stateMachine, CombatManager context, List<CombatState> children)
            : base(stateMachine, context)
        {
            if (children == null)
                throw new ArgumentNullException(nameof(children));
            var unique = new HashSet<CombatState>();
            foreach (CombatState child in children)
                if (child == null || !unique.Add(child))
                    throw new ArgumentException("Composite children must be non-null, distinct state instances.", nameof(children));
            _children = new List<CombatState>(children);
        }

        public override void Enter()
        {
            _active = true;
            _completedChildren.Clear();
            _enteredCount = 0;
            foreach (CombatState child in _children)
            {
                if (!_active)
                    return;
                _enteredCount++;
                child.Enter();
                if (_active)
                    _stateMachine.NotifyStateChanged(child);
            }
            CompleteIfReady();
        }

        public bool CompleteChild(CombatState state)
        {
            foreach (CombatState child in _children)
            {
                if (ReferenceEquals(child, state))
                {
                    _completedChildren.Add(child);
                    CompleteIfReady();
                    return true;
                }
                if (child is PlayUnitAnimationStates composite && composite.CompleteChild(state))
                    return true;
            }
            return false;
        }

        private void CompleteIfReady()
        {
            if (_active && _completedChildren.Count == _children.Count)
                Complete();
        }

        public override void Exit()
        {
            _active = false;
            for (int i = 0; i < _enteredCount; i++)
                _children[i].Exit();
        }

        public static void Queue<TState>(CombatManager combatManager, TState state, CombatState followingState = null)
            where TState : CombatState
        {
            if (state is PlayUnitAnimationState animation)
                QueueState(combatManager, animation, followingState);
            else
                QueueState(combatManager, state, followingState);
        }

        private static void QueueState<TState>(CombatManager combatManager, TState state, CombatState followingState)
            where TState : CombatState
        {
            if (combatManager.IsStopped || combatManager.StateMachine.CurrentState == null)
                return;

            bool resumeChoice = combatManager.IsChoosingAction;
            if (resumeChoice)
                combatManager.PushState((CombatState)combatManager.StateMachine.CurrentState);

            var children = new List<CombatState>();
            if (combatManager.PeekState() is PlayUnitAnimationStates pending &&
                pending.Children.Count > 0 && pending.Children[0] is TState)
            {
                combatManager.PopState();
                children.AddRange(pending.Children);
            }
            children.Add(state);

            if (followingState != null)
                combatManager.PushState(followingState);
            combatManager.PushState(new PlayUnitAnimationStates(combatManager.StateMachine, combatManager, children));
            if (resumeChoice)
                combatManager.ChangeToNextState();
        }
    }
}
