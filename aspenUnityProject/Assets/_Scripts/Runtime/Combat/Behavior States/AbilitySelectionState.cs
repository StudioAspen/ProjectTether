using _Scripts.Runtime.Combat.Combat_States;
using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class AbilitySelectionState : TileSelectionState
    {
        private Ability _selectedSourceAbility;
        private Unit _abilityOwner;
        private ResolvedAbility _previewAbility;
        public Ability SelectedAbility => _abilityOwner == _context.CombatManager.CurrentTurnUnit ? _selectedSourceAbility : null;
        private ResolvedAbility PreviewAbility => _previewAbility?.Caster == _context.CombatManager.CurrentTurnUnit ? _previewAbility : null;

        public AbilitySelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        public void SelectAbility(Ability sourceAbility)
        {
            _abilityOwner = _context.CombatManager.CurrentTurnUnit;
            _selectedSourceAbility = sourceAbility;
        }

        public override void Enter()
        {
            _previewAbility = ResolvedAbility.Resolve(_context.CombatManager.CurrentTurnUnit, SelectedAbility);
            base.Enter();
        }

        public override void Exit()
        {
            base.Exit();
            _previewAbility = null;
        }

        private protected override void Confirm()
        {
            if (_context.CombatManager.StateMachine.CurrentState is PickActionState actions)
                actions.TryCastAbility(SelectedTile, SelectedAbility);
        }

        private protected override IEnumerable<Tile> GetCandidateTiles()
        {
            return PreviewAbility?.GetAimCandidates() ?? Array.Empty<Tile>();
        }
        
        private protected override bool IsTileSelectable(Tile tile)
        {
            return Ability.CanCast(PreviewAbility, tile);
        }

        private protected override IEnumerable<Tile> GetSelectedAreaTiles(Tile center)
        {
            return PreviewAbility?.GetAreaTiles(center) ?? base.GetSelectedAreaTiles(center);
        }
    }
}
