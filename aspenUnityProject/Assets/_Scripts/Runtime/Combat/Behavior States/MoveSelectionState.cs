using System.Collections.Generic;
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

        private protected override IEnumerable<Tile> GetCandidateTiles()
        {
            Unit unit = _context.CombatManager.CurrentTurnUnit;
            return unit?.Suit?.EquippedClassData?.MoveTargetingStrategy?.GetCandidateTiles(unit) ?? new List<Tile>();
        }
        
        private protected override bool IsTileSelectable(Tile tile)
        {
            return MoveAction.CanStart(
                _context.CombatManager, _context.CombatManager.CurrentTurnUnit, tile);
        }
    }
}
