using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.UI;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Combat_States.Move
{
    public class UnitMoveState : UnitActionState, ICombatLoggable
    {
        public readonly Tile Tile;
        
        public UnitMoveState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit, Tile tile) : base(stateMachine, context, unit)
        {
            Tile = tile;
        }

        public override void Enter()
        {
            _context.UpdateBattleResult();
        }

        public override bool CanPerform()
        {
            return CanMove(Unit, Tile);
        }

        public static bool CanMove(Unit unit, Tile tile)
        {
            if (unit == null || tile == null)
                return false;

            if (unit.Health.IsDead || !unit.CanMoveToTile(tile))
                return false;

            if (!CombatPathfinder.TryFindPath(unit, tile, out var path))
                return false;

            return unit.Suit.EquippedClassData.MoveTargetingStrategy.IsPathTargetable(unit, path);
        }

        public void CompleteMovePresentation(UnitMoveState unitMoveState)
        {
            if (unitMoveState == null)
                return;

            if (unitMoveState != this)
                return;
            
            Unit.MoveToTile(Tile);
            Complete();
        }
        
        public string GetLogMessage()
        {
            return $"{Unit.Data.DisplayName} is moving to {Tile.GetDisplayName()}";
        }
    }
}
