using System.Collections.Generic;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tiles
{
    /// <summary>
    /// A* searches over the current battlefield with a cost of one per neighboring tile.
    /// Paths include the starting tile. Searches do not move units or consume movement.
    /// </summary>
    public static class CombatPathfinder
    {
        /// <summary>
        /// Finds a shortest path to a tile the unit can occupy.
        /// Returns false and an empty path when no route exists.
        /// </summary>
        public static bool TryFindPath(Unit unit, Tile destination, out List<Tile> path)
        {
            return TryFindPath(unit, destination, false, out path);
        }

        /// <summary>
        /// Finds a shortest path to an occupiable tile within the unit's class attack range.
        /// The target itself can be occupied by an opposing faction.
        /// </summary>
        public static bool TryFindPathToAttackRange(Unit unit, Tile target, out List<Tile> path)
        {
            return TryFindPath(unit, target, true, out path);
        }

        private static bool TryFindPath(Unit unit, Tile target, bool stopInAttackRange, out List<Tile> path)
        {
            path = new List<Tile>();
            if (unit == null || unit.Health.IsDead || unit.Tile == null || target == null)
                return false;

            CombatManager combatManager = unit.CombatManager;
            Tile start = unit.Tile;
            if (combatManager == null ||
                !combatManager.Tiles.TryGetValue(start.CubeCoordinates, out Tile boardStart) || boardStart != start ||
                !combatManager.Tiles.TryGetValue(target.CubeCoordinates, out Tile boardTarget) || boardTarget != target)
                return false;

            if (!stopInAttackRange && target != start && !target.CanAcceptUnit(unit))
                return false;

            int targetRange = stopInAttackRange ? unit.CurrentClassData.AttackRange : 0;

            // A simple open list is sufficient for the current 19-tile board.
            List<Tile> open = new() { start };
            HashSet<Tile> closed = new();
            Dictionary<Tile, Tile> cameFrom = new();
            Dictionary<Tile, int> costSoFar = new() { [start] = 0 };

            while (open.Count > 0)
            {
                int bestIndex = 0;
                int bestHeuristic = GetHeuristic(open[0], target, targetRange);
                int bestScore = costSoFar[open[0]] + bestHeuristic;

                for (int i = 1; i < open.Count; i++)
                {
                    int heuristic = GetHeuristic(open[i], target, targetRange);
                    int score = costSoFar[open[i]] + heuristic;
                    if (score > bestScore || (score == bestScore && heuristic >= bestHeuristic))
                        continue;

                    bestIndex = i;
                    bestHeuristic = heuristic;
                    bestScore = score;
                }

                Tile current = open[bestIndex];
                open.RemoveAt(bestIndex);

                int distance = CubeTileCoordinates.GetDistanceBetween(current.CubeCoordinates, target.CubeCoordinates);
                if (distance <= targetRange)
                {
                    path.Add(current);
                    while (cameFrom.TryGetValue(current, out Tile previous))
                    {
                        current = previous;
                        path.Add(current);
                    }

                    path.Reverse();
                    return true;
                }

                closed.Add(current);
                foreach (Vector3Int coordinate in CubeTileCoordinates.GetNeighboringCoordinates(current.CubeCoordinates))
                {
                    if (!combatManager.Tiles.TryGetValue(coordinate, out Tile neighbor) ||
                        closed.Contains(neighbor) || !neighbor.CanAcceptUnit(unit))
                        continue;

                    int newCost = costSoFar[current] + 1;
                    if (costSoFar.TryGetValue(neighbor, out int knownCost) && newCost >= knownCost)
                        continue;

                    cameFrom[neighbor] = current;
                    costSoFar[neighbor] = newCost;
                    if (!open.Contains(neighbor))
                        open.Add(neighbor);
                }
            }

            return false;
        }

        private static int GetHeuristic(Tile from, Tile target, int targetRange)
        {
            int distance = CubeTileCoordinates.GetDistanceBetween(from.CubeCoordinates, target.CubeCoordinates);
            return Mathf.Max(0, distance - targetRange);
        }
    }
}
