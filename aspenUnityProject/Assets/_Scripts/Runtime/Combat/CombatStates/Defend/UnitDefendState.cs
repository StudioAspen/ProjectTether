using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Combat.UI;
namespace _Scripts.Runtime.Combat.CombatStates.Defend
{
    public class UnitDefendState : UnitActionState, ICombatLoggable
    {
        public UnitDefendState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit) : base(stateMachine, context, unit) { }

        public static bool CanDefend(Unit unit)
        {
            return unit != null && !unit.Health.IsDead && !unit.IsStunned;
        }

        public override void Enter()
        {
            _context.UpdateBattleResult();
        }

        public override bool CanPerform()
        {
            return CanDefend(Unit);
        }

        public string GetLogMessage()
        {
            return $"{Unit.Data.DisplayName} is defending";
        }
    }
}
