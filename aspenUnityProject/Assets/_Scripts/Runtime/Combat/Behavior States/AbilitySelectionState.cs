using _Scripts.Runtime.Combat.Combat_States;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Tile_Targeting_Strategies;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class AbilitySelectionState : TileSelectionState
    {
        private Ability _selectedAbility;
        private Unit _abilityOwner;
        public Ability SelectedAbility => _abilityOwner == _context.CombatManager.CurrentTurnUnit ? _selectedAbility : null;

        public AbilitySelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        public void SelectAbility(Ability ability)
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
            return SelectedAbility?.AimTargetingStrategy?.GetCandidateTiles(unit) ?? new List<Tile>();
        }
        
        private protected override bool IsTileSelectable(Tile tile)
        {
            return Classes.Ability.CanCastAbility(_context.CombatManager.CurrentTurnUnit, tile, _selectedAbility);
        }

        private protected override IEnumerable<Tile> GetSelectedAreaTiles(Tile center)
        {
            TileTargetingStrategy strategy = SelectedAbility?.AreaTargetingStrategy;
            if (strategy == null)
                return base.GetSelectedAreaTiles(center);

            Unit unit = _context.CombatManager.CurrentTurnUnit;
            return strategy.GetCandidateTiles(unit, center)
                .Where(tile => strategy.IsTileTargetable(unit, center, tile));
        }
    }
}
