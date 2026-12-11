using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public class BasicAttackAction : CombatAction
    {
        public override bool EndsTurn => true;

        public readonly Tile Tile;

        public BasicAttackAction(CombatManager combatManager, Unit unit, Tile tile) : base(combatManager, unit)
        {
            Tile = tile;
        }

        public override bool CanStart()
        {
            return CanStart(_combatManager, Unit, Tile);
        }

        public static bool CanStart(CombatManager combatManager, Unit unit, Tile tile)
        {
            if (combatManager == null || unit == null || tile == null ||
                !ReferenceEquals(unit.CombatManager, combatManager) ||
                unit.Health.IsDead || unit.IsStunned || unit.Tile == null)
                return false;

            if (!combatManager.Tiles.TryGetValue(unit.Tile.CubeCoordinates, out Tile sourceTile) ||
                !ReferenceEquals(sourceTile, unit.Tile) ||
                !combatManager.Tiles.TryGetValue(tile.CubeCoordinates, out Tile targetTile) ||
                !ReferenceEquals(targetTile, tile))
                return false;

            return unit.Suit?.EquippedClassData?.BasicAttackTargetingStrategy?.IsTileTargetable(unit, tile) == true;
        }

        public override void Start()
        {
        }

        public override void Resolve()
        {
            var targets = new List<Unit>(Tile.Units); // Units may be removed on death.
            foreach (Unit targetUnit in targets)
                Unit.BasicAttack(targetUnit, Resolution);

            Unit.Suit.RegenerateEnergy(Unit.Suit.EquippedClassData.OnBasicAttackEnergyRegen);
        }

        public override void Complete()
        {
        }
        
        public override string GetLogMessage()
        {
            return $"{Unit.Data.DisplayName} attacked {Tile.GetDisplayName()}";
        }
    }
}
