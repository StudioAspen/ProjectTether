using System;
using System.Collections.Generic;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    /// <summary>
    /// Starts children together and waits for all of them, including synchronous completions.
    /// </summary>
    public class JoinedCombatAction : CombatAction
    {
        private readonly List<CombatAction> _joinedActions = new();
        private int _unfinishedJoinedActionCount;
        private bool _isStartingJoinedActions;
        private bool _isClosedToNewActions;

        /// <summary>
        /// The actions that start together and must all finish before this group can complete.
        /// </summary>
        public IReadOnlyList<CombatAction> JoinedActions => _joinedActions.AsReadOnly();

        /// <summary>
        /// Creates a group with a fixed set of actions to start together.
        /// </summary>
        public JoinedCombatAction(params CombatAction[] actions) : this(acceptsMoreActions: false)
        {
            if (actions == null)
                throw new ArgumentNullException(nameof(actions));
            foreach (CombatAction action in actions)
            {
                if (action == null)
                    throw new ArgumentNullException(nameof(actions));
                _joinedActions.Add(action);
            }
        }

        /// <summary>
        /// Creates an empty group and chooses whether it can accept more actions before completing.
        /// </summary>
        private protected JoinedCombatAction(bool acceptsMoreActions)
        {
            _isClosedToNewActions = !acceptsMoreActions;
        }

        /// <summary>
        /// Assigns the runner to this group and each joined action exactly once.
        /// </summary>
        public override void AssignRunner(CombatActionRunner runner)
        {
            base.AssignRunner(runner);
            foreach (CombatAction joinedAction in _joinedActions)
                joinedAction.AssignRunner(runner);
        }

        /// <summary>
        /// Adds an action while the group is open and starts it immediately if the group is already running.
        /// </summary>
        private protected void AddJoinedAction(CombatAction action)
        {
            if (_isClosedToNewActions || IsComplete || IsCancelled)
                throw new InvalidOperationException("This group is no longer accepting actions.");
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            if (ReferenceEquals(action, this))
                throw new InvalidOperationException("A joined group cannot contain itself.");

            if (Runner != null)
                action.AssignRunner(Runner);

            _joinedActions.Add(action);
            if (HasStarted && !_isStartingJoinedActions)
                Runner.RunBeforeAdvancingQueue(() => StartJoinedAction(action));
        }

        /// <summary>
        /// Stops accepting new actions and completes the group when its existing actions have finished.
        /// </summary>
        private protected void StopAcceptingActions()
        {
            _isClosedToNewActions = true;
            CompleteIfAllJoinedActionsHaveFinished();
        }

        /// <summary>
        /// Starts all joined actions before allowing the group to complete.
        /// </summary>
        private protected override void StartPresentation()
        {
            _isStartingJoinedActions = true;
            for (int i = 0; i < _joinedActions.Count && !IsCancelled; i++)
                StartJoinedAction(_joinedActions[i]);
            _isStartingJoinedActions = false;
            CompleteIfAllJoinedActionsHaveFinished();
        }

        /// <summary>
        /// Starts one joined action and tracks its completion as part of this group's unfinished work.
        /// </summary>
        private void StartJoinedAction(CombatAction action)
        {
            _unfinishedJoinedActionCount++;
            action.Start(() =>
            {
                _unfinishedJoinedActionCount--;
                CompleteIfAllJoinedActionsHaveFinished();
            });
        }

        /// <summary>
        /// Completes a started group only after it stops accepting actions and every joined action finishes.
        /// </summary>
        private void CompleteIfAllJoinedActionsHaveFinished()
        {
            if (HasStarted && _isClosedToNewActions && !_isStartingJoinedActions && _unfinishedJoinedActionCount == 0)
                Complete();
        }

        /// <summary>
        /// Cancels this group and all actions joined to it.
        /// </summary>
        public override void Cancel()
        {
            base.Cancel();
            foreach (CombatAction joinedAction in _joinedActions)
                joinedAction.Cancel();
        }
    }
}
