using System;
using _Scripts.Runtime.Combat.Combat_States.Animations;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Combat_States.Damage
{
    /// <summary>
    /// Resolves raw damage against defense and elemental affinity, then queues hit or death playback.
    /// </summary>
    public class ResolveUnitDamageState : ResolveCombatState
    {
        public readonly Unit Unit;
        public readonly float Damage;
        public readonly AttackStatType AttackStat;
        public readonly Element Element;
        public readonly IStatusEffectSource Source;
        /// <summary>
        /// Invoked after damage is applied, with the calculated damage and hit metadata.
        /// </summary>
        public event Action<DamageResult> OnDamageResolved = delegate { };

        public ResolveUnitDamageState(StateMachine<CombatManager> stateMachine, CombatManager context,
            Unit unit, float damage, AttackStatType attackStat, Element element, IStatusEffectSource source)
            : base(stateMachine, context)
        {
            Unit = unit;
            Damage = damage;
            AttackStat = attackStat;
            Element = element;
            Source = source;
        }

        private protected override void ApplyEffects()
        {
            if (Unit.Health.IsDead)
                return;

            DamageResult result;

            if (Damage < 0)
            {
                result = new DamageResult
                {
                    Damage = Mathf.RoundToInt(Damage),
                    Type = AttackStat,
                    Element = Element,
                    IsCritical = false
                };

                if (result.Damage < 0)
                {
                    Unit.QueueHealing(-result.Damage, Source);
                    OnDamageResolved?.Invoke(result);
                    return;
                }
                
                // For 0 damage rounding
                Unit.ApplyDamageImmediately(result, Source);
            }
            else
            {
                bool resolved = DamageResolver.TryResolve(_context, Unit, Damage, AttackStat, Element, Source, out result);
                
                if (!resolved)
                    return;
            }
            
            QueueLegacyDamagePresentation();
            OnDamageResolved?.Invoke(result);
        }
        
        private void QueueLegacyDamagePresentation()
        {
            PlayUnitPresentationState presentation = Unit.Health.IsDead
                ? new PlayUnitDeathPresentationState(_stateMachine, _context, Unit)
                : new PlayUnitHitPresentationState(_stateMachine, _context, Unit);

            CompositeState.Queue(_context, presentation);
        }
    }
}
