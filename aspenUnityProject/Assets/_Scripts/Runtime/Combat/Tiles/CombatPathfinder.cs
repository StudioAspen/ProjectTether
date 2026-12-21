using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Tile_Targeting_Strategies;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tiles
{
    /// <summary>
    /// Searches over the current battlefield with a cost of one per neighboring tile.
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
            return TryFindPath(unit, destination, null, out path);
        }

        /// <summary>
        /// Finds a shortest path to a tile from which the supplied ability can reach the target.
        /// The target may be occupied by an opposing faction if the strategy allows it.
        /// Returns false and an empty path if the ability has no strategy or no route exists.
        /// </summary>
        public static bool TryFindPathToAbilityRange(ResolvedAbility ability, Tile target, out List<Tile> path)
        {
            path = new List<Tile>();
            TileTargetingStrategy strategy = ability?.AimTargetingStrategy;
            if (strategy == null)
                return false;

            if (!ability.HasAreaEffects || ability.AreaTargetingStrategy == null)
                return TryFindPath(ability.Caster, target, strategy, out path);

            return TryFindPath(ability.Caster, target, origin => CanReachWithAbility(ability, origin, target), out path, null);
        }

        private static bool CanReachWithAbility(ResolvedAbility ability, Tile origin, Tile target)
        {
            if (ability.AimTargetingStrategy.IsTileTargetable(ability.Caster, origin, target))
                return true;

            foreach (Tile center in ability.AimTargetingStrategy.GetCandidateTiles(ability.Caster, origin))
            {
                if (center != target && ability.AimTargetingStrategy.IsTileTargetable(ability.Caster, origin, center) &&
                    ability.AreaTargetingStrategy.IsTileTargetable(ability.Caster, center, target))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Finds a shortest path from a hypothetical origin without moving the unit.
        /// </summary>
        public static bool TryFindPathFrom(Unit unit, Tile origin, Tile destination, out List<Tile> path)
        {
            path = new List<Tile>();
            return origin != null && TryFindPath(unit, destination, null, out path, origin);
        }

        /// <summary>
        /// Finds a shortest path to an occupiable origin from which the strategy can target the tile.
        /// A null strategy requires reaching the target tile itself.
        /// </summary>
        public static bool TryFindPath(Unit unit, Tile target, TileTargetingStrategy strategy, out List<Tile> path)
        {
            Func<Tile, bool> canReach = strategy == null ? null : origin => strategy.IsTileTargetable(unit, origin, target);
            return TryFindPath(unit, target, canReach, out path, null);
        }

        private static bool TryFindPath(Unit unit, Tile target, Func<Tile, bool> canReach, out List<Tile> path,
            Tile origin)
        {
            path = new List<Tile>();
            if (unit == null || unit.Health.IsDead || unit.Tile == null || target == null)
                return false;

            CombatManager combatManager = unit.CombatManager;
            Tile start = origin ?? unit.Tile;
            if (combatManager == null ||
                !combatManager.Tiles.TryGetValue(start.CubeCoordinates, out Tile boardStart) || boardStart != start ||
                !combatManager.Tiles.TryGetValue(target.CubeCoordinates, out Tile boardTarget) || boardTarget != target)
                return false;

            if (start != unit.Tile && !start.CanAcceptUnit(unit))
                return false;

            if (canReach == null && target != start && !target.CanAcceptUnit(unit))
                return false;

            // Every step has the same cost. BFS also supports strategies with no numeric radius.
            Queue<Tile> open = new();
            open.Enqueue(start);
            HashSet<Tile> visited = new() { start };
            Dictionary<Tile, Tile> cameFrom = new();

            while (open.Count > 0)
            {
                Tile current = open.Dequeue();
                if (canReach?.Invoke(current) ?? current == target)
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

                foreach (Vector3Int coordinate in CombatHexGrid.GetNeighboringCoordinates(current.CubeCoordinates))
                {
                    if (!combatManager.Tiles.TryGetValue(coordinate, out Tile neighbor) ||
                        visited.Contains(neighbor) || !neighbor.CanAcceptUnit(unit))
                        continue;

                    visited.Add(neighbor);
                    cameFrom[neighbor] = current;
                    open.Enqueue(neighbor);
                }
            }

            return false;
        }
    }
}
