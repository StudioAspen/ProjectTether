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
            if (!_unit.Health.IsDead)
            {
                _unit.EndTurn();
                _context.NotifyTurnEnd(_unit);
            }
            _context.SetCurrentTurnUnit(null);

            Complete();
        }
    }
}
