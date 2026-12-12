using _Scripts.Runtime.Combat.CombatStates;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.CombatStates.Basic_Attack;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class BasicAttackSelectionState : TileSelectionState
    {
        public BasicAttackSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        private protected override void Confirm()
        {
            if (_context.CombatManager.StateMachine.CurrentState is PickActionState actions)
                actions.TryBasicAttack(SelectedTile);
        }

        private protected override IEnumerable<Tile> GetCandidateTiles()
        {
            Unit unit = _context.CombatManager.CurrentTurnUnit;
            return unit?.Suit?.EquippedClassData?.BasicAttackTargetingStrategy?.GetCandidateTiles(unit) ?? new List<Tile>();
        }
        
        private protected override bool IsTileSelectable(Tile tile)
        {
            return UnitBasicAttackState.CanBasicAttack(_context.CombatManager.CurrentTurnUnit, tile);
        }
    }
}
