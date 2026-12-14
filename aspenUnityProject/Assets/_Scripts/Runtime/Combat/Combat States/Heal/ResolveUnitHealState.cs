using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Combat.Status_Effects;

namespace _Scripts.Runtime.Combat.CombatStates.Heal
{
    /// <summary>
    /// Applies healing and queues its reactions for playback after resolution.
    /// </summary>
    public class ResolveUnitHealState : ResolveCombatState
    {
        public readonly Unit Unit;
        public readonly int Amount;
        public readonly IStatusEffectSource Source;

        public ResolveUnitHealState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit, int amount, IStatusEffectSource source) : base(stateMachine, context)
        {
            Unit = unit;
            Amount = amount;
            Source = source;
        }

        private protected override void ApplyEffects()
        {
            Unit.ApplyHealingImmediately(Amount, Source);
        }
    }
}
