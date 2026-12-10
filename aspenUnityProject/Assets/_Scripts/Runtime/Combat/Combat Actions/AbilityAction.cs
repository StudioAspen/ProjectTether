using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public class AbilityAction : CombatAction
    {
        public override bool EndsTurn => true;

        public readonly Tile Tile;
        public readonly AbilitySO Ability;

        public List<Unit> TargetUnits = new();
        private int _completedUnits = 0;

        public AbilityAction(CombatManager combatManager, Unit unit, Tile tile, AbilitySO ability) : base(combatManager, unit)
        {
            Tile = tile;
            Ability = ability;
        }

        public override bool CanStart()
        {
            return CanStart(_combatManager, Unit, Tile, Ability);
        }

        public static bool CanStart(CombatManager combatManager, Unit unit, Tile tile, AbilitySO ability)
        {
            if (ability == null || combatManager == null || unit == null || tile == null ||
                !ReferenceEquals(unit.CombatManager, combatManager) ||
                unit.Health.IsDead || unit.IsStunned || unit.Tile == null)
                return false;

            if (!combatManager.Tiles.TryGetValue(unit.Tile.CubeCoordinates, out Tile sourceTile) ||
                !ReferenceEquals(sourceTile, unit.Tile) ||
                !combatManager.Tiles.TryGetValue(tile.CubeCoordinates, out Tile targetTile) ||
                !ReferenceEquals(targetTile, tile))
                return false;

            return ability.TargetingStrategy?.IsTileTargetable(unit, tile) == true;
        }

        public override void Start()
        {
            _completedUnits = 0;
        }

        public override void Resolve()
        {
            foreach (var tileEffect in Ability.TileEffects)
                Tile.StatusEffects.ApplyStatusEffect(tileEffect, Unit);
            
            foreach (var unitEffect in Ability.SelfUnitEffects)
                Unit.StatusEffects.ApplyStatusEffect(unitEffect, Unit);
        }

        public override void AddCompletionProgress()
        {
            _completedUnits++;
        }

        public override bool CanComplete()
        {
            return _completedUnits >= TargetUnits.Count;
        }

        public override void Complete()
        {
        }
    }
}
