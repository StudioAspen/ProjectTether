using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tiles
{
    public enum CubeCoordinateDirections
    {
        SE,
        SW,
        W,
        NW,
        NE,
        E
    }

    /// <summary>
    /// Coordinates, directions, and distances for the combat hex grid.
    /// Uses the canonical center-out tile ordering shared by combat runtime and encounter data.
    /// Tile indices in encounter assets map to these cube coordinates.
    /// </summary>
    public static class CombatHexGrid
    {
        public const int Radius = 2;
        public const int TileCount = 3 * Radius * (Radius + 1) + 1;

        private static readonly IReadOnlyList<Vector3Int> CoordinatesByTileIndex = BuildCoordinates();

        public static Vector3Int Vector(this CubeCoordinateDirections direction) => direction switch
        {
            CubeCoordinateDirections.SE => new Vector3Int(0, -1, 1),
            CubeCoordinateDirections.SW => new Vector3Int(-1, 0, 1),
            CubeCoordinateDirections.W => new Vector3Int(-1, 1, 0),
            CubeCoordinateDirections.NW => new Vector3Int(0, 1, -1),
            CubeCoordinateDirections.NE => new Vector3Int(1, 0, -1),
            CubeCoordinateDirections.E => new Vector3Int(1, -1, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, null)
        };

        public static CubeCoordinateDirections ToClosestCubeDirection(Vector2 vector)
        {
            float angle = Mathf.Atan2(vector.y, vector.x) * Mathf.Rad2Deg;
            int sector = Mathf.FloorToInt(Mathf.Repeat(angle + 30f, 360f) / 60f);

            return sector switch
            {
                0 => CubeCoordinateDirections.E,
                1 => CubeCoordinateDirections.NE,
                2 => CubeCoordinateDirections.NW,
                3 => CubeCoordinateDirections.W,
                4 => CubeCoordinateDirections.SW,
                _ => CubeCoordinateDirections.SE
            };
        }

        public static IReadOnlyList<Vector3Int> GetAll() => CoordinatesByTileIndex;

        public static Vector3Int GetCoordinate(int tileIndex)
        {
            if (tileIndex < 0 || tileIndex >= TileCount)
                throw new ArgumentOutOfRangeException(nameof(tileIndex));

            return CoordinatesByTileIndex[tileIndex];
        }

        public static bool TryGetTileIndex(Vector3Int coordinate, out int tileIndex)
        {
            for (int i = 0; i < CoordinatesByTileIndex.Count; i++)
            {
                if (CoordinatesByTileIndex[i] != coordinate)
                    continue;

                tileIndex = i;
                return true;
            }

            tileIndex = -1;
            return false;
        }

        private static IReadOnlyList<Vector3Int> BuildCoordinates()
        {
            List<Vector3Int> coordinates = new List<Vector3Int>(TileCount) { Vector3Int.zero };
            Vector3Int current = Vector3Int.zero;

            for (int ring = 1; ring <= Radius; ring++)
            {
                current += CubeCoordinateDirections.E.Vector();
                coordinates.Add(current);

                for (int southEastSteps = ring - 1; southEastSteps > 0; southEastSteps--)
                {
                    current += CubeCoordinateDirections.SE.Vector();
                    coordinates.Add(current);
                }

                for (int direction = (int)CubeCoordinateDirections.SW; direction < 6; direction++)
                {
                    for (int steps = ring; steps > 0; steps--)
                    {
                        current += ((CubeCoordinateDirections)direction).Vector();
                        coordinates.Add(current);
                    }
                }
            }

            return coordinates.AsReadOnly();
        }
        
        /// <summary>
        /// Returns board coordinates within the given hex radius, excluding the center.
        /// </summary>
        public static List<Vector3Int> GetNeighboringCoordinates(Vector3Int position, int range = 1)
        {
            if (range < 0)
                throw new ArgumentOutOfRangeException(nameof(range));

            List<Vector3Int> neighbors = new List<Vector3Int>(6);
            if (range == 0)
                return neighbors;

            // Preserve direction order for immediate neighbors.
            for (int direction = 0; direction < 6; direction++)
            {
                Vector3Int neighbor = position + ((CubeCoordinateDirections)direction).Vector();
                if (TryGetTileIndex(neighbor, out _))
                    neighbors.Add(neighbor);
            }

            if (range > 1)
            {
                foreach (Vector3Int coordinate in CoordinatesByTileIndex)
                {
                    int distance = GetDistanceBetween(position, coordinate);
                    if (distance > 1 && distance <= range)
                        neighbors.Add(coordinate);
                }
            }

            return neighbors;
        }

        public static bool TryGetClosestCubeCoordinate(
            Vector2 direction,
            Vector3Int origin,
            IReadOnlyList<Vector3Int> candidates,
            out Vector3Int closest)
        {
            closest = default;

            if (candidates == null || direction.sqrMagnitude == 0f)
                return false;

            closest = origin;

            bool isVerticalInput = direction.x == 0f;
            CubeCoordinateDirections inputDirection = ToClosestCubeDirection(direction);
            CubeCoordinateDirections alternateDirection = inputDirection;
            if (isVerticalInput)
            {
                // In the bird's-eye view, prefer top left for north and bottom right for south.
                inputDirection = direction.y > 0f ? CubeCoordinateDirections.NW : CubeCoordinateDirections.SE;
                alternateDirection = direction.y > 0f ? CubeCoordinateDirections.NE : CubeCoordinateDirections.SW;
            }

            Vector3Int neighbor = origin + inputDirection.Vector();
            Vector3Int alternateNeighbor = origin + alternateDirection.Vector();
            // Keep the current tile when the input points beyond the board's edge.
            if (!TryGetTileIndex(neighbor, out _) && !TryGetTileIndex(alternateNeighbor, out _))
                return true;

            foreach (Vector3Int candidate in candidates)
            {
                if (candidate != neighbor)
                    continue;

                closest = candidate;
                return true;
            }

            if (isVerticalInput)
            {
                foreach (Vector3Int candidate in candidates)
                {
                    if (candidate != alternateNeighbor)
                        continue;

                    closest = candidate;
                    return true;
                }
            }

            direction.Normalize();

            float bestDot = float.NegativeInfinity;
            bool bestIsPreferredDirection = false;

            foreach (Vector3Int candidate in candidates)
            {
                Vector3Int offset = candidate - origin;
                if (offset == Vector3Int.zero)
                    continue;

                // Project cube coordinates onto the 2D hex grid.
                Vector2 candidateDirection = new Vector2(
                    offset.x + offset.z * 0.5f,
                    -offset.z * Mathf.Sqrt(3f) * 0.5f
                ).normalized;

                // The selectable tiles also form an edge: don't jump into another hex direction.
                CubeCoordinateDirections candidateHexDirection = ToClosestCubeDirection(candidateDirection);
                if (candidateHexDirection != inputDirection && candidateHexDirection != alternateDirection)
                    continue;

                float dot = Vector2.Dot(direction, candidateDirection);
                bool isPreferredDirection = candidateHexDirection == inputDirection;
                bool equallyAligned = Mathf.Approximately(dot, bestDot);
                if (equallyAligned ? !isPreferredDirection || bestIsPreferredDirection : dot <= bestDot)
                    continue;

                bestDot = dot;
                bestIsPreferredDirection = isPreferredDirection;
                closest = candidate;
            }

            return true;
        }

        public static int GetDistanceBetween(Vector3Int from, Vector3Int to)
        {
            Vector3Int difference = to - from;
            return (Mathf.Abs(difference.x) + Mathf.Abs(difference.y) + Mathf.Abs(difference.z)) / 2;
        }
    }
}
