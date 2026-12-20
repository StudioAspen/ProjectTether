using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tile_Targeting_Strategies
{
    [System.Serializable]
    public class RangeTargetingStrategy : TileTargetingStrategy
    {
        [SerializeField, Min(0), MaxValue(3)] private int _range = 1;

        public RangeTargetingStrategy() : this(UnitTargetType.Any, 1)
        {
        }

        public RangeTargetingStrategy(UnitTargetType targetType, int range) : base(targetType)
        {
            _range = range;
        }

        public override List<Tile> GetCandidateTiles(Unit targeter, Tile origin)
        {
            return targeter == null ? new List<Tile>() : GetTilesInRange(origin, _range);
        }

        public override bool IsTileTargetable(Unit targeter, Tile origin, Tile target)
        {
            if (targeter == null || origin == null || target == null)
                return false;

            return IsFactionTargetable(targeter.Data.Faction, target.CurrentFaction) &&
                   GetCandidateTiles(targeter, origin).Contains(target);
        }

        public static List<Tile> GetTilesInRange(Tile center, int range)
        {
            if (center == null)
                return new();
            if (range < 0)
                return new();

            return center.CombatManager.Tiles.Values
                .Where(tile => range >= 3 ||
                               CombatHexGrid.GetDistanceBetween(center.CubeCoordinates, tile.CubeCoordinates) <= range)
                .ToList();
        }
    }
}
