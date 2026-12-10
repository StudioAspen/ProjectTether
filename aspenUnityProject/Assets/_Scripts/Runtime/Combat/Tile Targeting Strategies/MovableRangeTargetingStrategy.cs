using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tile_Targeting_Strategies
{
    [System.Serializable]
    public class MovableRangeTargetingStrategy : TileTargetingStrategy
    {
        [SerializeField, Min(0)] private int _range = 1;

        public MovableRangeTargetingStrategy()
        {
        }

        public MovableRangeTargetingStrategy(int range)
        {
            _range = Mathf.Max(0, range);
        }
        
        public override List<Tile> GetCandidateTiles(Unit targeter, Tile origin)
        {
            if (targeter == null || origin == null || _range <= 0)
                return new();

            // Distance is a lower bound on path length; blocked routes are rejected during validation.
            return origin.CombatManager.Tiles.Values
                .Where(tile => CubeTileCoordinates.GetDistanceBetween(origin.CubeCoordinates, tile.CubeCoordinates) <= _range)
                .ToList();
        }

        public override bool IsTileTargetable(Unit targeter, Tile origin, Tile target)
        {
            return targeter != null && origin != null && target != null &&
                   IsFactionTargetable(targeter.Data.Faction, target.CurrentFaction) &&
                   MoveAction.CanStart(targeter.CombatManager, targeter, target, _range, origin);
        }

        public static List<Tile> GetTilesInRange(Unit targeter, int range)
        {
            if (targeter == null || targeter.Tile == null || targeter.CombatManager == null || range <= 0)
                return new();

            return targeter.CombatManager.Tiles.Values
                .Where(tile => MoveAction.CanStart(targeter.CombatManager, targeter, tile, range))
                .ToList();
        }
    }
}
