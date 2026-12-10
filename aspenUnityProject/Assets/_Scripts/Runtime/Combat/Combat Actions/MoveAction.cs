using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public class MoveAction : CombatAction
    {
        public override bool EndsTurn => false;

        public readonly Tile Tile;

        private bool _isCompleted;

        public MoveAction(CombatManager combatManager, Unit unit, Tile tile) : base(combatManager, unit)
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
                !ReferenceEquals(unit.CombatManager, combatManager) || unit.Health.IsDead ||
                unit.Tile == null || !unit.CanMoveToTile(tile))
                return false;

            return unit.Suit?.EquippedClassData?.MoveTargetingStrategy?.IsTileTargetable(unit, tile) == true &&
                   CombatPathfinder.TryFindPath(unit, tile, out _);
        }

        public static bool CanStart(CombatManager combatManager, Unit unit, Tile tile, int range, Tile origin = null)
        {
            if (range <= 0 || combatManager == null || unit == null || tile == null ||
                !ReferenceEquals(unit.CombatManager, combatManager) ||
                unit.Health.IsDead || unit.Tile == null)
                return false;

            origin ??= unit.Tile;
            if (!unit.CanMove || unit.IsStunned || origin == tile || !tile.CanAcceptUnit(unit))
                return false;

            if (origin == unit.Tile && !unit.CanMoveToTile(tile))
                return false;

            if (!CombatPathfinder.TryFindPathFrom(unit, origin, tile, out var path))
                return false;

            // Paths include the starting tile, so movement costs one less than the tile count.
            int steps = path.Count - 1;
            return steps > 0 && steps <= range;
        }

        public override void Start()
        {
            Unit.MoveToTile(Tile);
        }

        public override void Resolve()
        {
   
        }

        public override void AddCompletionProgress()
        {
            _isCompleted = true;
        }

        public override bool CanComplete()
        {
            return _isCompleted;
        }

        public override void Complete()
        {
            
        }
    }
}
