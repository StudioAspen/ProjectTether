using _Scripts.Runtime.Combat;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.VFX;

namespace _Scripts.Runtime.VFX
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CombatManagerBehavior))]
    public class CombatVfxManager : MonoBehaviour
    {
        [SerializeField, Required] private VisualEffect _onHitVfxPrefab;

        private CombatManagerBehavior _combatManagerBehavior;
        private CombatManager _combatManager;
        private bool _isSubscribedToCombatEvents;

        private void Awake()
        {
            _combatManagerBehavior = GetComponent<CombatManagerBehavior>();
        }

        private void Start()
        {
            SubscribeToCombatEvents();
        }

        private void OnEnable()
        {
            SubscribeToCombatEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromCombatEvents();
        }

        private void SubscribeToCombatEvents()
        {
            if (_isSubscribedToCombatEvents)
                return;

            _combatManager = _combatManagerBehavior.CombatManager;
            if (_combatManager == null)
                return;

            _combatManager.OnUnitDamaged += OnUnitDamaged;
            _combatManager.OnUnitHealed += OnUnitHealed;
            _isSubscribedToCombatEvents = true;
        }

        private void UnsubscribeFromCombatEvents()
        {
            if (!_isSubscribedToCombatEvents)
                return;

            if (_combatManager == null)
                return;

            _combatManager.OnUnitDamaged -= OnUnitDamaged;
            _combatManager.OnUnitHealed -= OnUnitHealed;
            _isSubscribedToCombatEvents = false;
        }

        private void OnUnitDamaged(IStatusEffectSource source, Unit unit, int damage)
        {
            if (_combatManagerBehavior.UnitBehaviors.TryGetValue(unit, out UnitBehavior unitBehavior) && unitBehavior != null)
                VfxSpawner.PlayOneShotVfx(_onHitVfxPrefab, unitBehavior.transform.position);
        }
        
        private void OnUnitHealed(IStatusEffectSource source, Unit unit, int damage)
        {
            if (_combatManagerBehavior.UnitBehaviors.TryGetValue(unit, out UnitBehavior unitBehavior) && unitBehavior != null)
                VfxSpawner.PlayOneShotVfx(_onHitVfxPrefab, unitBehavior.transform.position);
        }
    }
}
