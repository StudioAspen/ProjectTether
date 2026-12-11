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

            if (!unit.Suit.CanUseAbility(ability))
                return false;

            return ability.TargetingStrategy?.IsTileTargetable(unit, tile) == true;
        }

        public override void Start()
        {
        }

        public override void Resolve()
        {
            if (Unit == null || Tile == null)
                return;

            if (!Unit.Suit.TryConsumeAbilityCost(Ability))
                return;

            foreach (var tileEffect in Ability.TileEffects)
                Tile.StatusEffects.ApplyStatusEffect(tileEffect, Unit, Resolution);

            foreach (var unitEffect in Ability.SelfUnitEffects)
                Unit.StatusEffects.ApplyStatusEffect(unitEffect, Unit, Resolution);
        }

        public override void Complete()
        {
        }
        
        public override string GetLogMessage()
        {
            return $"{Unit.Data.DisplayName} casted {Ability.DisplayName} on {Tile.GetDisplayName()}";
        }
    }
}
