using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public class BasicAttackAction : CombatAction
    {
        public override bool EndsTurn => true;

        public readonly Tile Tile;

        public List<Unit> TargetUnits = new();
        private int _completedUnits = 0;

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

            int distance = CubeTileCoordinates.GetDistanceBetween(
                unit.Tile.CubeCoordinates, tile.CubeCoordinates);

            return distance > 0 &&
                   distance <= unit.CurrentClassData.AttackRange &&
                   tile.CanBeAttackedByFaction(unit.Data.Faction);
        }

        public override void Start()
        {
            _completedUnits = 0;
        }

        public override void Resolve()
        {
            TargetUnits = new(Tile.Units); // Make a copy because units may be removed from death
            foreach (Unit targetUnit in TargetUnits)
                Unit.BasicAttack(targetUnit);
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
