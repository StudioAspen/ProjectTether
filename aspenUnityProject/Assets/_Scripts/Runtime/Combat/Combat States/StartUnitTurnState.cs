using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States
{
    public class StartUnitTurnState : ResolveCombatState
    {
        private readonly Unit _unit;

        public StartUnitTurnState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit) : base(stateMachine, context)
        {
            _unit = unit;
        }

        private protected override void ApplyEffects()
        {
            _context.UpdateBattleResult();
            if (_context.IsStopped)
                return;

            if (!_unit.Health.IsDead)
                _unit.StartTurn();
        }
    }
}
