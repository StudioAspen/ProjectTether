using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tiles
{
    /// <summary>
    /// The canonical center-out tile ordering used by combat runtime and encounter data.
    /// Tile indices in encounter assets map to these cube coordinates.
    /// </summary>
    public static class CubeTileCoordinates
    {
        public const int Radius = 2;
        public const int TileCount = 3 * Radius * (Radius + 1) + 1;

        private static readonly IReadOnlyList<Vector3Int> CoordinatesByTileIndex = BuildCoordinates();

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
        
        public static List<Vector3Int> GetNeighboringCoordinates(Vector3Int position)
        {
            List<Vector3Int> neighbors = new List<Vector3Int>(6);

            for (int direction = 0; direction < 6; direction++)
            {
                Vector3Int neighbor = position + ((CubeCoordinateDirections)direction).Vector();
                if (TryGetTileIndex(neighbor, out _))
                    neighbors.Add(neighbor);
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

            direction.Normalize();

            float bestDot = float.NegativeInfinity;
            bool found = false;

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

                float dot = Vector2.Dot(direction, candidateDirection);
                if (dot <= bestDot)
                    continue;

                bestDot = dot;
                closest = candidate;
                found = true;
            }

            return found;
        }

        public static int GetDistanceBetween(Vector3Int from, Vector3Int to)
        {
            Vector3Int difference = to - from;
            return (Mathf.Abs(difference.x) + Mathf.Abs(difference.y) + Mathf.Abs(difference.z)) / 2;
        }
    }
}
