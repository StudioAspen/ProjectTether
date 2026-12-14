using System;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.CombatStates.Damage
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

            DamageResult result = Damage < 0
                ? new DamageResult
                {
                    Damage = UnityEngine.Mathf.RoundToInt(Damage),
                    Type = AttackStat,
                    Element = Element,
                    IsCritical = false
                }
                : DamageCalculator.CalculateDamage(_context, Unit, Damage, AttackStat, Element);
            Unit.ApplyDamageImmediately(result, Source);
            OnDamageResolved?.Invoke(result);
        }
    }
}
