using System;
using UnityEngine;

namespace _Scripts.Runtime.State_Machine
{
    public class StateMachine<TContext>
    {
        public readonly TContext Context;
        public State<TContext> CurrentState { get; private set; }
        public event Action<State<TContext>> OnStateChanged = delegate { }; 

        public StateMachine(TContext context)
        {
            Context = context;
        }
        
        /// <summary>
        /// Changes the current state to the new state.
        /// If the new state is the same as the current state, it will not change unless forceChangeToSameState is true.
        /// </summary>
        public void ChangeState(State<TContext> newState, bool forceChangeToSameState = false)
        {
            if (newState == null)
                return;

            if(CurrentState == newState && !forceChangeToSameState)
                return;
            
            CurrentState?.Exit();
            CurrentState = newState;
            CurrentState?.Enter();
            
            OnStateChanged?.Invoke(CurrentState);
        }

        public void Update()
        {
            CurrentState?.Update();
        }

        public void Dispose()
        {
            CurrentState?.Dispose();
            OnStateChanged = null;
        }
    }
}