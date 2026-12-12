using System;
using System.Collections.Generic;

namespace _Scripts.Runtime.State_Machine
{
    public class StateMachine<TContext>
    {
        public readonly TContext Context;
        public State<TContext> CurrentState { get; private set; }
        public State<TContext> PreviousState { get; private set; }
        public event Action<State<TContext>> OnStateChanged = delegate { };

        private enum StateMachineStatus
        {
            ReadyForChange,
            Exiting,
            ProcessingChanges,
            Disposed
        }

        private StateMachineStatus _status;
        private readonly Queue<(State<TContext> State, bool ForceChange)> _pendingChanges = new();

        /// <summary>
        /// Whether a state is queued or the current state is already being exited.
        /// </summary>
        public bool HasPendingTransition => _status == StateMachineStatus.Exiting || _pendingChanges.Count > 0;

        public StateMachine(TContext context)
        {
            Context = context;
        }
        
        /// <summary>
        /// Changes the current state to the new state.
        /// If the new state is the same as the current state, it will not change unless forceChangeToSameState is true.
        /// Requests made during a transition run after its lifecycle callbacks and notifications finish.
        /// </summary>
        public void ChangeState(State<TContext> newState, bool forceChangeToSameState = false)
        {
            if (newState == null || _status == StateMachineStatus.Disposed)
                return;

            _pendingChanges.Enqueue((newState, forceChangeToSameState));
            if (_status == StateMachineStatus.ReadyForChange)
                ProcessPendingChanges();
        }

        private void ProcessPendingChanges()
        {
            if (_status == StateMachineStatus.Disposed)
                return;

            while (_pendingChanges.Count > 0)
            {
                var change = _pendingChanges.Dequeue();
                if (ReferenceEquals(CurrentState, change.State) && !change.ForceChange)
                    continue;

                State<TContext> previous = CurrentState;
                _status = StateMachineStatus.Exiting;
                previous?.Exit();
                if (_status == StateMachineStatus.Disposed)
                    return;

                PreviousState = previous;
                CurrentState = change.State;
                _status = StateMachineStatus.ProcessingChanges;
                CurrentState.Enter();
                if (_status == StateMachineStatus.Disposed)
                    return;

                NotifyStateChanged(CurrentState);
            }
            if (_status != StateMachineStatus.Disposed)
                _status = StateMachineStatus.ReadyForChange;
        }

        /// <summary>
        /// Notifies subscribers of a state without replacing the current state.
        /// </summary>
        public void NotifyStateChanged(State<TContext> state)
        {
            if (_status == StateMachineStatus.Disposed)
                return;
            bool processAfterNotification = _status == StateMachineStatus.ReadyForChange;
            if (processAfterNotification)
                _status = StateMachineStatus.ProcessingChanges;
            OnStateChanged?.Invoke(state);
            if (processAfterNotification)
                ProcessPendingChanges();
        }

        public void Update()
        {
            CurrentState?.Update();
        }

        public void Dispose()
        {
            if (_status == StateMachineStatus.Disposed)
                return;

            State<TContext> stateToExit = _status == StateMachineStatus.Exiting ? null : CurrentState;
            _status = StateMachineStatus.Disposed;
            _pendingChanges.Clear();
            stateToExit?.Exit();
            CurrentState = null;
            PreviousState = null;
            OnStateChanged = null;
        }
    }
}
