using System;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public class CombatActionRunner
    {
        private readonly CombatManager _combatManager;
        private CombatAction _pendingAction;
        public bool IsPendingAction => _pendingAction != null;
        
        public event Action<CombatAction> OnActionStarted = delegate { };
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
            
            if (action == null)
                return;
            
            if (IsPendingAction)
            {
                Debug.LogWarning($"Failed to start action, {_pendingAction.GetType()} is still pending");
                return;
            }

            _pendingAction = action;
            if (!action.CanStart())
            {
                _pendingAction = null;
                return;
            }
            
            action.Start();
            OnActionStarted?.Invoke(action);
        }

        public void ResolvePendingAction(CombatAction action)
        {
            if (action == null || !ReferenceEquals(_pendingAction, action))
                return;
            
            action.Resolve();
            
            if(action.CanComplete())
                ForceCompletePendingAction(action);
        }

        public Action CreatePendingActionCompletionCallback()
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

                if (action.CanComplete())
                    ForceCompletePendingAction(action);
            };
        }
        
        private void ForceCompletePendingAction(CombatAction action)
        {
            if (action == null || !ReferenceEquals(_pendingAction, action))
                return;
            
            _pendingAction = null;
            action.Complete();
            
            _combatManager.UpdateBattleResult();
            
            OnActionCompleted?.Invoke(action);
        }
    }
}