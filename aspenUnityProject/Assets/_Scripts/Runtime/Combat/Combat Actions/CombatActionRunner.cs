using System;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public class CombatActionRunner
    {
        public enum State
        {
            Ready,
            Pending,
            Resolved
        }
        
        private readonly CombatManager _combatManager;
        
        public State CurrentState { get; private set; }
        public bool IsReady => CurrentState == State.Ready;
        
        private CombatAction _pendingAction;
        
        public event Action<CombatAction> OnActionStarted = delegate { };
        public event Action<CombatAction> OnActionResolved = delegate { };
        public event Action<CombatAction> OnActionCompleted = delegate { };

        public CombatActionRunner(CombatManager combatManager)
        {
            _combatManager = combatManager;
        }

        public void Dispose()
        {
            OnActionStarted = null;
            OnActionResolved = null;
            OnActionCompleted = null;
            _pendingAction = null;
            CurrentState = State.Ready;
        }
        
        public void StartAction(CombatAction action)
        {
            if (_combatManager.IsBattleOver)
                return;
            
            if (CurrentState != State.Ready)
            {
                Debug.LogWarning($"Failed to start action, {_pendingAction.GetType().Name} is in progress");
                return;
            }
            
            if (action == null || action.Unit == null || action.Resolution.IsComplete)
                return;

            // Only current turn unit can start action
            if (!ReferenceEquals(action.Unit, _combatManager.CurrentTurnUnit))
                return;

            _pendingAction = action;
            if (!action.CanStart())
            {
                _pendingAction = null;
                return;
            }
            
            action.Start();
            CurrentState = State.Pending;
            OnActionStarted?.Invoke(action);
        }

        public void ResolvePendingAction(CombatAction action)
        {
            if (CurrentState != State.Pending)
                return;
            
            if (action == null || !ReferenceEquals(_pendingAction, action))
                return;
            
            action.Resolution.OnCompleted += () =>
            {
                if (CurrentState != State.Resolved || !ReferenceEquals(_pendingAction, action))
                    return;

                ForceCompleteResolvedAction(action);
            };

            action.Resolve();
            CurrentState = State.Resolved;
            OnActionResolved?.Invoke(action);

            // Synchronous animation fallbacks may have already released their work.
            // Completion is allowed only after every effect has had a chance to register.
            action.Resolution.CloseRegistration();
        }
        
        private void ForceCompleteResolvedAction(CombatAction action)
        {
            if (CurrentState != State.Resolved)
                return;
            
            if (action == null || !ReferenceEquals(_pendingAction, action))
                return;
            
            action.Complete();
            _pendingAction = null;
            CurrentState = State.Ready;
            
            _combatManager.UpdateBattleResult();

            if (action.EndsTurn)
                _combatManager.StartNextTurn();
            
            OnActionCompleted?.Invoke(action);
        }
    }
}
