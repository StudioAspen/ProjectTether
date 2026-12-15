using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Combat_States.Move;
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

        private protected override void Confirm()
        {
            if (_context.CombatManager.StateMachine.CurrentState is PickActionState actions)
                actions.TryMove(SelectedTile);
        }

        private protected override IEnumerable<Tile> GetCandidateTiles()
        {
            Unit unit = _context.CombatManager.CurrentTurnUnit;
            return unit?.Suit?.EquippedClassData?.MoveTargetingStrategy?.GetCandidateTiles(unit) ?? new List<Tile>();
        }
        
        private protected override bool IsTileSelectable(Tile tile)
        {
            return UnitMoveState.CanMove(_context.CombatManager.CurrentTurnUnit, tile);
        }
    }
}
