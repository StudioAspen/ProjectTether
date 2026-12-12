using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.UI;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.CombatStates.Basic_Attack
{
    public class UnitBasicAttackState : UnitActionState, ICombatLoggable
    {
        public readonly Tile Tile;
        
        public UnitBasicAttackState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit, Tile tile) : base(stateMachine, context, unit)
        {
            Tile = tile;
        }

        public override void Enter()
        {
            _context.UpdateBattleResult();
        }

        public override bool CanPerform()
        {
            return CanBasicAttack(Unit, Tile);
        }

        public static bool CanBasicAttack(Unit unit, Tile tile)
        {
            if (unit == null || tile == null)
                return false;

            if (unit.Health.IsDead || unit.IsStunned)
                return false;

            return unit.Suit.EquippedClassData.BasicAttackTargetingStrategy.IsTileTargetable(unit, tile);
        }

        public string GetLogMessage()
        {
            return $"{Unit.Data.DisplayName} is attacking {Tile.GetDisplayName()}";
        }
    }
}
