using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using AYellowpaper.SerializedCollections;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tile_Targeting_Strategies
{
    [Serializable]
    public class LineTargetingStrategy : TileTargetingStrategy
    {
        [SerializeField, SerializedDictionary("Direction", "Range",
             Order = SerializedDictionaryOrder.EnumDeclaration,
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<CubeCoordinateDirections, int> _directionRanges = new()
        {
            [CubeCoordinateDirections.SE] = 0,
            [CubeCoordinateDirections.SW] = 0,
            [CubeCoordinateDirections.W] = 0,
            [CubeCoordinateDirections.NW] = 0,
            [CubeCoordinateDirections.NE] = 0,
            [CubeCoordinateDirections.E] = 0,
        };

        public IReadOnlyDictionary<CubeCoordinateDirections, int> DirectionRanges => _directionRanges;

        public LineTargetingStrategy() : this(UnitTargetType.Any, null)
        {
        }

        public LineTargetingStrategy(UnitTargetType targetType, IReadOnlyDictionary<CubeCoordinateDirections, int> directionRanges,
            bool includeCenter = true) : base(targetType, includeCenter)
        {
            foreach (CubeCoordinateDirections direction in Enum.GetValues(typeof(CubeCoordinateDirections)))
                _directionRanges[direction] = directionRanges != null && directionRanges.TryGetValue(direction, out int range)
                    ? Mathf.Max(0, range)
                    : 0;
        }

        public override List<Tile> GetCandidateTiles(Unit targeter, Tile origin)
        {
            List<Tile> candidates = new();
            if (targeter == null || origin == null || _directionRanges == null)
                return candidates;

            candidates.Add(origin);

            // Extend rays from the center. Occupants and intervening tiles do not block targeting.
            foreach (Tile tile in origin.CombatManager.Tiles.Values)
            {
                int distance = CombatHexGrid.GetDistanceBetween(origin.CubeCoordinates, tile.CubeCoordinates);
                if (distance == 0)
                    continue;

                foreach (var directionRange in _directionRanges)
                {
                    if (directionRange.Value < distance)
                        continue;

                    Vector3Int offset = directionRange.Key.Vector() * distance;
                    if (tile.CubeCoordinates != origin.CubeCoordinates + offset)
                        continue;

                    candidates.Add(tile);
                    break;
                }
            }

            return candidates;
        }

        public override bool IsTileTargetable(Unit targeter, Tile origin, Tile target)
        {
            return GetCandidateTiles(targeter, origin).Contains(target) &&
                   IsTargetTypeAllowed(targeter, origin, target);
        }
    }
}
