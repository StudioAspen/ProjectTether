using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States
{
    public class EndUnitTurnState : CombatState
    {
        private readonly Unit _unit;

        public EndUnitTurnState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit) : base(stateMachine, context)
        {
            _unit = unit;
        }

        public override void Enter()
        {
            _context.UpdateBattleResult();
            if (_context.IsStopped)
                return;

            if (!_unit.Health.IsDead)
                _unit.EndTurn();
            _context.SetCurrentTurnUnit(null);

            Complete();
        }
    }
}
