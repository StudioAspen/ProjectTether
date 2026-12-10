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
            OnActionCompleted = null;
        }
        
        public void StartAction(CombatAction action)
        {
            if (_combatManager.IsBattleOver)
                return;
            
            if (CurrentState != State.Ready)
            {
                Debug.LogWarning($"Failed to start action, {_pendingAction.GetType()} is in progress");
                return;
            }
            
            if (action == null || action.Unit == null)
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
            
            action.Resolve();
            CurrentState = State.Resolved;
            OnActionResolved?.Invoke(action);
            
            if(action.CanComplete())
                ForceCompleteResolvedAction(action);
        }

        public Action CreateResolvedActionCompletionCallback()
        {
            CombatAction action = _pendingAction;
            bool reported = false;

            return () =>
            {
                if (reported)
                    return;

                reported = true;

                if (action == null || !ReferenceEquals(_pendingAction, action))
                    return;

                action.AddCompletionProgress();

                if (CurrentState == State.Resolved && action.CanComplete())
                    ForceCompleteResolvedAction(action);
            };
        }
        
        private void ForceCompleteResolvedAction(CombatAction action)
        {
            if (CurrentState == State.Ready)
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
