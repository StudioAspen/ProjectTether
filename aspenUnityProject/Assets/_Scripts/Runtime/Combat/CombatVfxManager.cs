using _Scripts.Runtime.Combat;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.VFX;

namespace _Scripts.Runtime.VFX
{
    [DisallowMultipleComponent]
    public class CombatVfxManager : CombatPresenter
    {
        [SerializeField, Required] private VisualEffect _onHitVfxPrefab;

        private protected override void SubscribeToEvents()
        {
            _combatManager.OnUnitDamaged += OnUnitDamaged;
            _combatManager.OnUnitHealed += OnUnitHealed;
        }

        private protected override void UnsubscribeToEvents()
        {
            _combatManager.OnUnitDamaged -= OnUnitDamaged;
            _combatManager.OnUnitHealed -= OnUnitHealed;
        }

        private void OnUnitDamaged(IStatusEffectSource source, Unit unit, DamageResult result)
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
