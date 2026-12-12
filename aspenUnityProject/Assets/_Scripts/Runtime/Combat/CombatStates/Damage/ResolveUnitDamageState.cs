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
        public event Action<int> OnDamageResolved = delegate { };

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

            int damage = Damage < 0
                ? UnityEngine.Mathf.RoundToInt(Damage)
                : DamageCalculator.CalculateDamage(_context, Unit, Damage, AttackStat, Element);
            Unit.ApplyDamage(damage, Source);
            OnDamageResolved?.Invoke(damage);
        }

        public static void Queue(ResolveUnitDamageState damageState)
        {
            CombatManager combatManager = damageState.Unit.CombatManager;
            if (combatManager.StateMachine.CurrentState == null)
            {
                if (!combatManager.IsStopped)
                    damageState.ApplyEffects();
                return;
            }

            PlayUnitAnimationStates.Queue(combatManager, damageState);
        }
    }
}
