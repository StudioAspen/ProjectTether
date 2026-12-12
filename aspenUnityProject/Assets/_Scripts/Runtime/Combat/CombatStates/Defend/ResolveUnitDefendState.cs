using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.CombatStates.Defend
{
    public class ResolveUnitDefendState : ResolveCombatState
    {
        public readonly Unit Unit;

        public ResolveUnitDefendState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit) : base(stateMachine, context)
        {
            Unit = unit;
        }

        private protected override void ApplyEffects()
        {
            if (!UnitDefendState.CanDefend(Unit))
                return;
            Unit.SetDefending(true);
            _context.TurnQueue.SpeedUpNextTurn(Unit, Unit.Suit.EquippedClassData.DefendSpeedMultiplier);
        }
    }
}
