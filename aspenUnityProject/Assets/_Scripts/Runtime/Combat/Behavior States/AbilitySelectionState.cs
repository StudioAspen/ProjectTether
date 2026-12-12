using _Scripts.Runtime.Combat.CombatStates;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.CombatStates.Ability;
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

        private protected override void Confirm()
        {
            if (_context.CombatManager.StateMachine.CurrentState is PickActionState actions)
                actions.TryCastAbility(SelectedTile, _selectedAbility);
        }

        private protected override IEnumerable<Tile> GetCandidateTiles()
        {
            Unit unit = _context.CombatManager.CurrentTurnUnit;
            return SelectedAbility?.TargetingStrategy?.GetCandidateTiles(unit) ?? new List<Tile>();
        }
        
        private protected override bool IsTileSelectable(Tile tile)
        {
            return UnitCastAbilityState.CanCastAbility(_context.CombatManager.CurrentTurnUnit, tile, _selectedAbility);
        }
    }
}
