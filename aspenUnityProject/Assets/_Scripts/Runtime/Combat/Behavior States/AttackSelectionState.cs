using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class AttackSelectionState : TileSelectionState
    {
        public AttackSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        private protected override CombatAction CreateOnConfirmAction(Unit unit, Tile target)
        {
            return new BasicAttackAction(_context.CombatManager, unit, target);
        }

        private protected override bool IsValidTileOption(Tile tile)
        {
            Unit unit = _context.CombatManager.CurrentTurnUnit;
            return GetNeighboringTiles(unit.Tile, unit.CurrentClassData.AttackRange).Contains(tile);
        }
        
        private protected override bool IsTileSelectable(Tile tile)
        {
            return BasicAttackAction.CanStart(
                _context.CombatManager, _context.CombatManager.CurrentTurnUnit, tile);
        }
    }
}
