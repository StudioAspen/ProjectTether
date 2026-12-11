using System;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    /// <summary>
    /// A single-use unit command or presentation action whose own completion callback releases its work.
    /// </summary>
    public abstract class CombatAction
    {
        /// <summary>
        /// Releases the action from its owning group or runner after its completion handlers and reactions finish.
        /// </summary>
        private Action _notifyOwnerOfCompletion;

        /// <summary>
        /// Whether completion handlers have returned, allowing finished reactions to release this action.
        /// </summary>
        private bool _hasFinishedCompletionHandlers;

        /// <summary>
        /// Records whether a presentation handler has already been registered for this action.
        /// </summary>
        private bool _hasRegisteredPresentation;

        /// <summary>
        /// Starts the registered presentation after all action-start observers have been notified.
        /// </summary>
        private Action<Action> _presentationStartCallback;

        /// <summary>
        /// The combat manager used by unit actions; not needed by presentation-only actions.
        /// </summary>
        private protected readonly CombatManager _combatManager;

        /// <summary>
        /// The unit performing this action, or null for presentation-only actions.
        /// </summary>
        public readonly Unit Unit;

        /// <summary>
        /// Whether a unit performs this action and applies gameplay effects when it completes.
        /// False for presentation callbacks and joined groups.
        /// </summary>
        public bool IsUnitAction { get; }

        /// <summary>
        /// Collects joined reactions created by a unit action; null for presentation-only actions.
        /// </summary>
        public ActionReactionGroup Reactions { get; }

        /// <summary>
        /// Whether the action was skipped because it was no longer eligible when it started.
        /// </summary>
        public bool WasSkipped { get; private set; }

        /// <summary>
        /// Whether this action ends the turn when it is the command that initiated the sequence.
        /// </summary>
        public virtual bool EndsTurn => false;

        /// <summary>
        /// Creates a presentation action without a unit, gameplay effects, or turn policy.
        /// </summary>
        private protected CombatAction() { }

        /// <summary>
        /// Creates a unit action with a battle context and an open group for its reactions.
        /// </summary>
        private protected CombatAction(CombatManager combatManager, Unit unit)
        {
            _combatManager = combatManager;
            Unit = unit;
            IsUnitAction = true;
            Reactions = new ActionReactionGroup();
        }

        /// <summary>
        /// The runner assigned when this action is scheduled; an action can only be scheduled once.
        /// </summary>
        public CombatActionRunner Runner { get; private set; }

        /// <summary>
        /// Whether the runner has begun processing this action, including checking its eligibility.
        /// </summary>
        public bool HasStarted { get; private set; }

        /// <summary>
        /// Whether completion has begun for this action; its joined reactions may still be running.
        /// </summary>
        public bool IsComplete { get; private set; }

        /// <summary>
        /// Whether cancellation prevents this action from completing or invoking further success callbacks.
        /// </summary>
        public bool IsCancelled { get; private set; }

        /// <summary>
        /// Raised during completion before the reaction group stops accepting actions and the queue can advance.
        /// Handlers may append further actions or join reactions to this action's open group.
        /// </summary>
        public event Action<CombatAction> OnCompleted;

        /// <summary>
        /// Assigns the runner to this action and its reactions exactly once.
        /// Joined groups also assign it to their nested actions, rejecting duplicate or cyclic ownership.
        /// </summary>
        public virtual void AssignRunner(CombatActionRunner runner)
        {
            if (Runner != null)
                throw new InvalidOperationException("Each action instance can only be scheduled once.");

            Runner = runner ?? throw new ArgumentNullException(nameof(runner));
            Reactions?.AssignRunner(runner);
        }

        /// <summary>
        /// Starts this scheduled action once, rechecks eligibility, and begins its presentation.
        /// The supplied callback releases the action only after its completion handlers and reactions finish.
        /// </summary>
        public void Start(Action notifyOwnerOfCompletion)
        {
            if (HasStarted || IsCancelled)
                throw new InvalidOperationException("An action can only start once.");

            _notifyOwnerOfCompletion = notifyOwnerOfCompletion;
            HasStarted = true;
            Runner.RunBeforeAdvancingQueue(() =>
            {
                Reactions?.Start(NotifyOwnerWhenActionAndReactionsFinish);
                if (IsCancelled || IsComplete)
                    return;

                // Queued reactions revalidate when they actually start, without requiring the current-turn unit.
                if ((IsUnitAction && (Unit == null || Unit.Health.IsDead)) || !CanStart())
                {
                    WasSkipped = true;
                    Complete();
                    return;
                }

                OnBeforePresentation();
                if (IsCancelled || IsComplete)
                    return;
                Runner.NotifyActionStarted(this);
                if (!IsCancelled && !IsComplete)
                    StartPresentation();
            });
        }

        /// <summary>
        /// Returns whether the action's gameplay requirements currently allow it to start.
        /// Commands are checked before acceptance and queued reactions are checked when they start.
        /// </summary>
        public virtual bool CanStart() => true;

        /// <summary>
        /// Applies start-time gameplay changes before notifying action-start observers.
        /// </summary>
        private protected virtual void OnBeforePresentation() { }

        /// <summary>
        /// Applies the unit action's gameplay effects when its presentation completes.
        /// </summary>
        private protected virtual void ApplyEffects() { }

        /// <summary>
        /// Starts the registered presentation with this action's completion callback.
        /// Completes immediately when no presentation handler was registered.
        /// </summary>
        private protected virtual void StartPresentation()
        {
            // All start observers are notified before presentation can complete synchronously.
            Action<Action> startPresentation = _presentationStartCallback;
            _presentationStartCallback = null;
            if (startPresentation != null)
                startPresentation.Invoke(Complete);
            else
                Complete();
        }

        /// <summary>
        /// Registers a unit action's presentation during the runner's action-start event.
        /// The handler runs after all start observers return and receives this action's completion callback.
        /// </summary>
        public void RegisterPresentation(Action<Action> startPresentation)
        {
            if (!HasStarted || IsComplete || IsCancelled)
                return;
            if (!IsUnitAction)
                throw new InvalidOperationException("Use CallbackCombatAction for presentation without a unit.");
            if (_hasRegisteredPresentation)
                throw new InvalidOperationException("Presentation has already started for this action.");
            if (startPresentation == null)
                throw new ArgumentNullException(nameof(startPresentation));

            _hasRegisteredPresentation = true;
            _presentationStartCallback = startPresentation;
        }

        /// <summary>
        /// Returns a readable description of the action for the combat log.
        /// </summary>
        public virtual string GetLogMessage()
        {
            return Unit == null ? GetType().Name : $"{Unit.Data.DisplayName} performed a {GetType().Name}";
        }

        /// <summary>
        /// Completes this action once, invokes completion handlers, and stops accepting new reactions.
        /// Releases the action from its owning group or runner once its reactions have also finished.
        /// Calls before starting, after completion, or after cancellation are ignored.
        /// </summary>
        public void Complete()
        {
            if (!HasStarted || IsComplete || IsCancelled)
                return;

            Runner.RunBeforeAdvancingQueue(() =>
            {
                IsComplete = true;
                if (IsUnitAction && !WasSkipped)
                    ApplyEffects();
                if (IsCancelled)
                    return;

                OnCompleted?.Invoke(this);
                if (IsCancelled)
                    return;

                Runner.NotifyActionCompleted(this);
                if (IsCancelled)
                    return;

                OnCompleted = null;
                _hasFinishedCompletionHandlers = true;
                Reactions?.StopAcceptingReactions();
                NotifyOwnerWhenActionAndReactionsFinish();
            });
        }

        /// <summary>
        /// Releases this action once its completion handlers and all joined reactions have finished.
        /// The owner callback is cleared before invocation so it cannot release the action twice.
        /// </summary>
        private void NotifyOwnerWhenActionAndReactionsFinish()
        {
            if (IsCancelled || !_hasFinishedCompletionHandlers || (Reactions != null && !Reactions.IsComplete))
                return;

            Action notifyOwnerOfCompletion = _notifyOwnerOfCompletion;
            _notifyOwnerOfCompletion = null;
            notifyOwnerOfCompletion?.Invoke();
        }

        /// <summary>
        /// Cancels this action and its reactions, and discards presentation and success callbacks.
        /// </summary>
        public virtual void Cancel()
        {
            IsCancelled = true;
            _presentationStartCallback = null;
            _notifyOwnerOfCompletion = null;
            OnCompleted = null;
            Reactions?.Cancel();
        }
    }

    /// <summary>
    /// Adapts an animation, tween, or other callback-based operation into a presentation action.
    /// </summary>
    public sealed class CallbackCombatAction : CombatAction
    {
        /// <summary>
        /// Starts the operation and receives the callback that completes this action.
        /// </summary>
        private readonly Action<Action> _startPresentation;

        /// <summary>
        /// Creates a presentation action from an operation that invokes a callback when finished.
        /// </summary>
        public CallbackCombatAction(Action<Action> startPresentation)
        {
            _startPresentation = startPresentation ?? throw new ArgumentNullException(nameof(startPresentation));
        }

        /// <summary>
        /// Starts the supplied operation with this action's own completion callback.
        /// </summary>
        private protected override void StartPresentation() => _startPresentation.Invoke(Complete);
    }
}
