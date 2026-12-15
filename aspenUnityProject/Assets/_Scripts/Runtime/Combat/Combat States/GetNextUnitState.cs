using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using UnityEngine;
namespace _Scripts.Runtime.Combat.Combat_States
{
    public class GetNextUnitState : CombatState
    {
        public GetNextUnitState(StateMachine<CombatManager> stateMachine, CombatManager context) : base(stateMachine, context) { }

        public override void Enter()
        {
            _context.UpdateBattleResult();
            if (_context.IsStopped)
                return;

            Unit unit = _context.TurnQueue.ConsumeNextUnitTurn();
            _context.SetCurrentTurnUnit(unit);
            if (unit == null)
            {
                Debug.LogError("No unit in queue to select from");
                return;
            }

            unit.PrepareForTurn();
            _context.PushState(new EndUnitTurnState(_stateMachine, _context, unit));
            _context.PushState(new StartUnitTurnState(_stateMachine, _context, unit));
            _context.PushState(new PickActionState(_stateMachine, _context, unit));
            Complete();
        }
    }
}
