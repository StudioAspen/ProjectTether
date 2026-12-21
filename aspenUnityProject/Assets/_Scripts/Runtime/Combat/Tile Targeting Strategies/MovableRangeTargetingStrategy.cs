using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tile_Targeting_Strategies
{
    [System.Serializable]
    public class MovableRangeTargetingStrategy : TileTargetingStrategy
    {
        [SerializeField, Min(0)] private int _range = 1;

        public MovableRangeTargetingStrategy() : this(UnitTargetType.SameFactionAndNeutral, 1)
        {
        }

        public MovableRangeTargetingStrategy(UnitTargetType type, int range, bool includeCenter = false) : base(type, includeCenter)
        {
            _range = Mathf.Max(0, range);
        }
        
        public override List<Tile> GetCandidateTiles(Unit targeter, Tile origin)
        {
            if (targeter == null || origin == null || _range < 0)
                return new();

            // Distance is a lower bound on path length; blocked routes are rejected during validation.
            return origin.CombatManager.Tiles.Values
                .Where(tile => CombatHexGrid.GetDistanceBetween(origin.CubeCoordinates, tile.CubeCoordinates) <= _range)
                .ToList();
        }

        public override bool IsTileTargetable(Unit targeter, Tile origin, Tile target)
        {
            return _range >= 0 && CombatPathfinder.TryFindPathFrom(targeter, origin, target, out var path) &&
                   IsPathTargetable(targeter, path);
        }

        public override bool IsPathTargetable(Unit targeter, IReadOnlyList<Tile> path)
        {
            return path.Count > 0 && path.Count - 1 <= _range &&
                   IsTargetTypeAllowed(targeter, path[0], path[path.Count - 1]);
        }

        public static List<Tile> GetTilesInRange(Unit targeter, int range)
        {
            if (targeter == null || targeter.Tile == null || targeter.CombatManager == null ||
                targeter.Health.IsDead || range <= 0)
                return new();

            var strategy = new MovableRangeTargetingStrategy(UnitTargetType.Any, range);
            return targeter.CombatManager.Tiles.Values
                .Where(tile => targeter.CanMoveToTile(tile) && strategy.IsTileTargetable(targeter, tile))
                .ToList();
        }
    }
}
