using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class MoveSelectionState : TileSelectionState
    {
        public MoveSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        private protected override CombatAction CreateOnConfirmAction(Unit unit, Tile target)
        {
            return new MoveAction(_context.CombatManager, unit, target);
        }

        private protected override bool IsValidTileOption(Tile tile)
        {
            Unit unit = _context.CombatManager.CurrentTurnUnit;
            return GetNeighboringTiles(unit.Tile, unit.CurrentClassData.MoveRange).Contains(tile);
        }
        
        private protected override bool IsTileSelectable(Tile tile)
        {
            Unit unit = _context.CombatManager.CurrentTurnUnit;
            return GetReachableTiles(unit.Tile, unit.CurrentClassData.MoveRange,
                unit.CanMoveToTile).Contains(tile);
        }
    }
}
