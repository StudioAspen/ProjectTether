using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class AbilitySelectionState : TileSelectionState
    {
        private AbilitySO _selectedAbility;
        private Unit _abilityOwner;
        public AbilitySO SelectedAbility => _abilityOwner == _context.CombatManager.CurrentTurnUnit ? _selectedAbility : null;

        public AbilitySelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        public void SelectAbility(AbilitySO ability)
        {
            _selectedAbility = ability;
            _abilityOwner = _context.CombatManager.CurrentTurnUnit;
        }

        private protected override CombatAction CreateOnConfirmAction(Unit unit, Tile target)
        {
            return new AbilityAction(_context.CombatManager, unit, target, SelectedAbility);
        }

        private protected override IEnumerable<Tile> GetCandidateTiles()
        {
            Unit unit = _context.CombatManager.CurrentTurnUnit;
            return SelectedAbility?.TargetingStrategy?.GetCandidateTiles(unit) ?? new List<Tile>();
        }
        
        private protected override bool IsTileSelectable(Tile tile)
        {
            return AbilityAction.CanStart(
                _context.CombatManager, _context.CombatManager.CurrentTurnUnit, tile, SelectedAbility);
        }
    }
}
