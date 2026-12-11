using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

namespace _Scripts.Runtime.Combat.UI
{
    public class CombatLogUI : CombatUI
    {
        [SerializeField, Required] private TMP_Text _debugText;
        [SerializeField, Min(0f)] private float _textVisibilityDuration = 1.5f;
        [SerializeField, Min(0f)] private float _textFadeDuration = 1f;
        
        private protected override void SubscribeToEvents()
        {
            _combatManager.CombatActionRunner.OnActionStarted += OnActionStarted;
            _combatManager.OnUnitDamaged += OnUnitDamaged;
            _combatManager.OnUnitHealed += OnUnitHealed;
            _combatManager.OnUnitDeath += OnUnitDeath;
            
            Log("");
        }

        private protected override void UnsubscribeToEvents()
        {
            _combatManager.CombatActionRunner.OnActionStarted -= OnActionStarted;
            _combatManager.OnUnitDamaged -= OnUnitDamaged;
            _combatManager.OnUnitHealed -= OnUnitHealed;
            _combatManager.OnUnitDeath -= OnUnitDeath;
        }

        private void Log(string message)
        {
            _debugText.text = message;

            _debugText.DOKill();
            _debugText.alpha = 1f;
            DOVirtual.DelayedCall(_textVisibilityDuration, () =>
            {
                _debugText.DOFade(0f, _textFadeDuration);
            }).SetId(_debugText);
        }
        
        private void OnActionStarted(CombatAction action)
        {
            Log(action.GetLogMessage());
        }
        
        private void OnUnitDamaged(IStatusEffectSource source, Unit unit, int damage)
        {
            // Death is raised before damage, so preserve the death message on lethal hits.
            if (unit.Health.IsDead)
                return;

            Log($"{unit.Data.DisplayName} took {damage} damage from {source.GetDisplayName()}");
        }

        private void OnUnitHealed(IStatusEffectSource source, Unit unit, int amount)
        {
            Log($"{unit.Data.DisplayName} healed {amount} from {source.GetDisplayName()}");
        }

        private void OnUnitDeath(Unit unit)
        {
            Log($"{unit.Data.DisplayName} died");
        }
    }
}
