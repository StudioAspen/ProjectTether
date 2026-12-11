using System;
using System.Collections.Generic;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    /// <summary>
    /// Runs queued combat commands and presentation groups until all active and queued work finishes.
    /// Advances the turn only after the entire sequence completes.
    /// </summary>
    public sealed class CombatActionRunner : IDisposable
    {
        /// <summary>
        /// Actions and joined groups waiting to start in the order they were appended.
        /// </summary>
        private readonly Queue<CombatAction> _actionsWaitingToStart = new();

        /// <summary>
        /// The combat manager whose turn actions and battle result this runner controls.
        /// </summary>
        private readonly CombatManager _combatManager;

        /// <summary>
        /// Counts nested callbacks that must return before the queue can advance.
        /// </summary>
        private int _callbacksInProgress;

        /// <summary>
        /// Prevents callbacks from entering queue advancement while it is already in progress.
        /// </summary>
        private bool _isAdvancingQueue;

        /// <summary>
        /// Whether disposal has stopped this runner from accepting or starting further work.
        /// </summary>
        private bool _isDisposed;

        /// <summary>
        /// The queued action or explicitly joined group currently running, including any unfinished reactions.
        /// </summary>
        public CombatAction ActiveQueueEntry { get; private set; }

        /// <summary>
        /// The command that initiated the sequence and determines whether its completion ends the turn.
        /// </summary>
        public CombatAction InitiatingAction { get; private set; }

        /// <summary>
        /// The number of queued entries waiting to start, excluding the active entry and its children.
        /// </summary>
        public int QueuedActionCount => _actionsWaitingToStart.Count;

        /// <summary>
        /// Whether a started sequence is still processing active or queued work.
        /// </summary>
        public bool IsSequenceRunning { get; private set; }

        /// <summary>
        /// Whether a sequence is running or any active or queued work remains.
        /// </summary>
        public bool HasUnfinishedWork => IsSequenceRunning || ActiveQueueEntry != null || _actionsWaitingToStart.Count > 0;

        /// <summary>
        /// Whether the runner is usable and has no command, active action, or queued work.
        /// </summary>
        public bool IsReadyForNewSequence => !_isDisposed && InitiatingAction == null && !HasUnfinishedWork;

        /// <summary>
        /// Raised for an eligible action after its start-time changes and before presentation begins.
        /// Includes presentation actions and joined groups as well as unit actions.
        /// </summary>
        public event Action<CombatAction> OnActionStarted;

        /// <summary>
        /// Raised when an action completes, before its reaction group stops accepting actions and the queue advances.
        /// Skipped actions are excluded; handlers may append further work to the sequence.
        /// </summary>
        public event Action<CombatAction> OnActionCompleted;

        /// <summary>
        /// Raised after a command is accepted and queued, before its sequence begins running.
        /// </summary>
        public event Action<CombatAction> OnSequenceStarting;

        /// <summary>
        /// Raised after all active and queued work finishes and battle and turn updates have run.
        /// Receives the turn action that initiated the completed sequence.
        /// </summary>
        public event Action<CombatAction> OnSequenceCompleted;

        /// <summary>
        /// Raised after active and queued work is explicitly cancelled without advancing the turn.
        /// Receives the turn action that initiated the cancelled sequence.
        /// </summary>
        public event Action<CombatAction> OnSequenceCancelled;

        /// <summary>
        /// Creates a runner for the combat manager's turn actions and presentation.
        /// </summary>
        public CombatActionRunner(CombatManager combatManager)
        {
            _combatManager = combatManager ?? throw new ArgumentNullException(nameof(combatManager));
        }

        /// <summary>
        /// Validates and starts a command for the current-turn unit when the battle and runner are ready.
        /// Returns whether the command was accepted; appended reactions remain part of the same sequence.
        /// </summary>
        public bool TryStartTurnAction(CombatAction action)
        {
            if (!CanStartTurnAction(action))
                return false;

            InitiatingAction = action;
            Append(action);
            OnSequenceStarting?.Invoke(action);
            StartSequence();
            return true;
        }

        /// <summary>
        /// Appends an action after existing queued work and advances a running sequence when possible.
        /// An accepted turn action must have initiated the sequence before more work can be appended.
        /// </summary>
        public void Append(CombatAction action)
        {
            if (InitiatingAction == null)
                throw new InvalidOperationException("Start a combat command before appending reactions.");
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            action.AssignRunner(this);
            _actionsWaitingToStart.Enqueue(action);
            AdvanceQueue();
        }

        /// <summary>
        /// Appends a group whose children start together and must all finish before the next queued entry starts.
        /// </summary>
        public void AppendJoined(params CombatAction[] actions) => Append(new JoinedCombatAction(actions));

        /// <summary>
        /// Starts queued work unless a sequence is already running or the queue is empty.
        /// Called after accepting the initiating action and notifying sequence-start observers.
        /// </summary>
        private void StartSequence()
        {
            if (IsSequenceRunning || _actionsWaitingToStart.Count == 0)
                return;

            IsSequenceRunning = true;
            AdvanceQueue();
        }

        /// <summary>
        /// Checks that the runner can begin a sequence and that the current-turn unit can perform the action.
        /// </summary>
        private bool CanStartTurnAction(CombatAction action)
        {
            if (!IsReadyForNewSequence || _combatManager.IsBattleOver)
                return false;

            return action != null && action.IsUnitAction && action.Unit != null && action.Runner == null &&
                   !action.IsCancelled && !action.Unit.Health.IsDead &&
                   ReferenceEquals(action.Unit, _combatManager.CurrentTurnUnit) && action.CanStart();
        }

        /// <summary>
        /// Notifies observers that an eligible action is ready to begin its presentation.
        /// </summary>
        public void NotifyActionStarted(CombatAction action) => OnActionStarted?.Invoke(action);

        /// <summary>
        /// Notifies completion observers unless the action was skipped when it started.
        /// </summary>
        public void NotifyActionCompleted(CombatAction action)
        {
            if (!action.WasSkipped)
                OnActionCompleted?.Invoke(action);
        }

        /// <summary>
        /// Invokes a callback and defers queue advancement until all nested callbacks return.
        /// This lets completion handlers finish appending or joining work before the sequence can end.
        /// </summary>
        public void RunBeforeAdvancingQueue(Action callback)
        {
            _callbacksInProgress++;
            callback.Invoke();
            _callbacksInProgress--;
            AdvanceQueue();
        }

        /// <summary>
        /// Starts queued entries until one remains active, or completes the sequence when no work remains.
        /// Returns while another queue advancement or action callback is in progress.
        /// </summary>
        private void AdvanceQueue()
        {
            if (_isAdvancingQueue || _callbacksInProgress > 0 || !IsSequenceRunning)
                return;

            _isAdvancingQueue = true;
            while (IsSequenceRunning && ActiveQueueEntry == null)
            {
                if (_actionsWaitingToStart.Count == 0)
                    CompleteSequence();
                else
                    StartNextQueuedAction();
            }
            _isAdvancingQueue = false;
        }

        /// <summary>
        /// Starts the next queue entry and arranges to release it when that action or group finishes.
        /// </summary>
        private void StartNextQueuedAction()
        {
            CombatAction nextQueueEntry = _actionsWaitingToStart.Dequeue();
            ActiveQueueEntry = nextQueueEntry;
            nextQueueEntry.Start(() => ReleaseCompletedQueueEntry(nextQueueEntry));
        }

        /// <summary>
        /// Clears the active queue entry when its own completion callback reports that it has finished.
        /// </summary>
        private void ReleaseCompletedQueueEntry(CombatAction completedQueueEntry)
        {
            if (ReferenceEquals(ActiveQueueEntry, completedQueueEntry))
                ActiveQueueEntry = null;
        }

        /// <summary>
        /// Releases the initiating command, updates the battle result, and advances the turn when required.
        /// Notifies sequence observers after battle and turn updates finish.
        /// </summary>
        private void CompleteSequence()
        {
            IsSequenceRunning = false;
            CombatAction initiatingAction = InitiatingAction;
            InitiatingAction = null;
            if (_isDisposed)
                return;

            _combatManager.UpdateBattleResult();
            if (initiatingAction.EndsTurn || _combatManager.CurrentTurnUnit?.Health.IsDead == true)
                _combatManager.StartNextTurn();
            OnSequenceCompleted?.Invoke(initiatingAction);
        }

        /// <summary>
        /// Cancels active and queued actions and notifies cancellation observers when work was present.
        /// Does not invoke success callbacks or advance the turn.
        /// </summary>
        public void Cancel()
        {
            bool hadUnfinishedWork = HasUnfinishedWork;
            CombatAction initiatingAction = InitiatingAction;
            InitiatingAction = null;
            IsSequenceRunning = false;
            ActiveQueueEntry?.Cancel();
            ActiveQueueEntry = null;
            while (_actionsWaitingToStart.Count > 0)
                _actionsWaitingToStart.Dequeue().Cancel();
            if (hadUnfinishedWork || initiatingAction != null)
                OnSequenceCancelled?.Invoke(initiatingAction);
        }

        /// <summary>
        /// Stops the runner, cancels its active and queued work, and releases all event subscribers.
        /// </summary>
        public void Dispose()
        {
            _isDisposed = true;
            Cancel();
            OnActionStarted = null;
            OnActionCompleted = null;
            OnSequenceStarting = null;
            OnSequenceCompleted = null;
            OnSequenceCancelled = null;
        }
    }
}
