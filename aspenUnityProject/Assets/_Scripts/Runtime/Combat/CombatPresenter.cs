using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public abstract class CombatPresenter : MonoBehaviour
    {
        private protected CombatManagerBehavior _combatManagerBehavior;
        private protected CombatManager _combatManager;
        
        private bool _isSubscribedToCombatEvents;

        public void Init(CombatManagerBehavior combatManagerBehavior)
        {
            TryUnsubscribe();

            _combatManagerBehavior = combatManagerBehavior;
            _combatManager = _combatManagerBehavior.CombatManager;
            
            OnInit();
            TrySubscribe();
        }

        private protected virtual void OnInit()
        {
            
        }
        
        private void OnEnable()
        {
            TrySubscribe();
        }
        
        private void OnDisable()
        {
            TryUnsubscribe();
        }

        private void TrySubscribe()
        {
            if (_isSubscribedToCombatEvents || !isActiveAndEnabled)
                return;

            if (_combatManagerBehavior == null)
                return;
            
            if (_combatManager == null)
                return;
            
            // A subscription hook can hide its own panel and trigger OnDisable.
            _isSubscribedToCombatEvents = true;
            SubscribeToEvents();
        }

        private void TryUnsubscribe()
        {
            if (!_isSubscribedToCombatEvents)
                return;

            _isSubscribedToCombatEvents = false;
            UnsubscribeToEvents();
        }

        private protected virtual void SubscribeToEvents()
        {
            
        }
        
        private protected virtual void UnsubscribeToEvents()
        {
            
        }
    }
}
