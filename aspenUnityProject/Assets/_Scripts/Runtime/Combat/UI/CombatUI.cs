using UnityEngine;

namespace _Scripts.Runtime.Combat.UI
{
    public abstract class CombatUI : MonoBehaviour
    {
        private protected CombatManagerBehavior _combatManagerBehavior;
        private protected CombatManager _combatManager;
        
        private bool _isSubscribedToCombatEvents;

        private void Awake()
        {
            _combatManagerBehavior = FindAnyObjectByType<CombatManagerBehavior>();
            
            OnAwake();
        }

        private protected virtual void OnAwake()
        {
            
        }
        
        private void Start()
        {
            _combatManager = _combatManagerBehavior.CombatManager;
            TrySubscribe();
            
            OnStart();
        }

        private protected virtual void OnStart()
        {
            
        }

        private void OnEnable()
        {
            TrySubscribe();

            OnOnEnable();
        }
        
        private protected virtual void OnOnEnable()
        {
            
        }
        
        private void OnDisable()
        {
            TryUnsubscribe();

            OnOnDisable();
        }
        
        private protected virtual void OnOnDisable()
        {
            
        }

        private void TrySubscribe()
        {
            if (_isSubscribedToCombatEvents)
                return;

            if (_combatManagerBehavior == null)
                return;
            
            if (_combatManager == null)
                return;
            
            SubscribeToEvents();
            _isSubscribedToCombatEvents = true;
        }

        private void TryUnsubscribe()
        {
            if (!_isSubscribedToCombatEvents)
                return;

            if (_combatManagerBehavior == null)
                return;
            
            if (_combatManager == null)
                return;
            
            UnsubscribeToEvents();
            _isSubscribedToCombatEvents = false;
        }

        private protected virtual void SubscribeToEvents()
        {
            
        }
        
        private protected virtual void UnsubscribeToEvents()
        {
            
        }
    }
}