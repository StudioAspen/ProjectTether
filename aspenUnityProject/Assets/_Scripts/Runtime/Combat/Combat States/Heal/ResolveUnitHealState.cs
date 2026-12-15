using _Scripts.Runtime.Combat.Combat_States.Animations;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Combat.Status_Effects;

namespace _Scripts.Runtime.Combat.Combat_States.Heal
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
            if (Unit.Health.IsDead || Amount < 0)
                return;
            
            Unit.ApplyHealingImmediately(Amount, Source);
            QueueLegacyHealPresentation();
        }

        private void QueueLegacyHealPresentation()
        {
            CompositeState.Queue<PlayUnitPresentationState>(
                _context, 
                new PlayUnitHealPresentationState(_stateMachine, _context, Unit));
        }
    }
}
