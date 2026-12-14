using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

namespace _Scripts.Runtime.Combat.UI
{
    public class CombatLogUI : CombatPresenter
    {
        [SerializeField, Required] private TMP_Text _debugText;
        [SerializeField, Min(0f)] private float _textVisibilityDuration = 1.5f;
        [SerializeField, Min(0f)] private float _textFadeDuration = 1f;
        
        private protected override void SubscribeToEvents()
        {
            _combatManager.StateMachine.OnStateChanged += OnCombatStateChanged;
            _combatManager.OnUnitDamaged += OnUnitDamaged;
            _combatManager.OnUnitHealed += OnUnitHealed;
            _combatManager.OnUnitDeath += OnUnitDeath;
            
            Log("");
        }

        private protected override void UnsubscribeToEvents()
        {
            _combatManager.StateMachine.OnStateChanged -= OnCombatStateChanged;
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
        
        private void OnCombatStateChanged(State<CombatManager> state)
        {
            if (state is ICombatLoggable loggable)
                Log(loggable.GetLogMessage());
        }
        
        private void OnUnitDamaged((IStatusEffectSource source, Unit damagedUnit, DamageResult result) damage)
        {
            Log($"{damage.damagedUnit.Data.DisplayName} took {damage.result.Damage} damage from {damage.source.GetDisplayName()}");
        }

        private void OnUnitHealed((IStatusEffectSource source, Unit healedUnit, int healAmount) heal)
        {
            Log($"{heal.healedUnit.Data.DisplayName} healed {heal.healAmount} from {heal.source.GetDisplayName()}");
        }

        private void OnUnitDeath(Unit unit)
        {
            Log($"{unit.Data.DisplayName} died");
        }
    }
}
