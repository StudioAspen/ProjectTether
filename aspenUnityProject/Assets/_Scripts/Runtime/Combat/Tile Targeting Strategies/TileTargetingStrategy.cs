using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tile_Targeting_Strategies
{
    [System.Serializable]
    public abstract class TileTargetingStrategy
    {
        public enum UnitTargetType
        {
            Any = 0,
            SameFactionAndNeutral = 1,
            SameFactionOnly = 2,
            OpposingFactionAndNeutral = 3,
            OpposingFactionOnly = 4,
        }

        [SerializeField] private protected UnitTargetType _targetType;
        [field: SerializeField] public bool IncludeCenter { get; private set; } = true;
        
        public TileTargetingStrategy(UnitTargetType targetType, bool includeCenter = true)
        {
            _targetType = targetType;
            IncludeCenter = includeCenter;
        }
        
        public List<Tile> GetCandidateTiles(Unit targeter)
        {
            return targeter == null ? new List<Tile>() : GetCandidateTiles(targeter, targeter.Tile);
        }

        /// <summary>
        /// Returns tiles in the targeting area before target type, occupancy, or action validation.
        /// </summary>
        public abstract List<Tile> GetCandidateTiles(Unit targeter, Tile origin);

        public bool IsTileTargetable(Unit targeter, Tile tile)
        {
            return targeter != null && IsTileTargetable(targeter, targeter.Tile, tile);
        }

        /// <summary>
        /// Evaluates targeting from an origin without moving the unit or changing the board.
        /// </summary>
        public abstract bool IsTileTargetable(Unit targeter, Tile origin, Tile tile);

        /// <summary>
        /// Evaluates targeting along a non-empty path that includes its origin and destination.
        /// </summary>
        public virtual bool IsPathTargetable(Unit targeter, IReadOnlyList<Tile> path)
        {
            return IsTileTargetable(targeter, path[0], path[path.Count - 1]);
        }

        private protected bool IsTargetTypeAllowed(Unit targeter, Tile origin, Tile target)
        {
            if (!IncludeCenter && target == origin)
                return false;

            Faction targeterFaction = targeter.Data.Faction;
            Faction targetFaction = target.CurrentFaction;
            bool sameFaction = targeterFaction == targetFaction;
            bool neutralTarget = targetFaction == Faction.Neutral;
            // Neutral units oppose both Ally and Enemy; other factions only oppose each other.
            bool opposingFaction = !sameFaction && (targeterFaction == Faction.Neutral || !neutralTarget);

            return _targetType switch
            {
                UnitTargetType.Any => true,
                UnitTargetType.SameFactionAndNeutral => sameFaction || neutralTarget,
                UnitTargetType.SameFactionOnly => sameFaction,
                UnitTargetType.OpposingFactionAndNeutral => opposingFaction || neutralTarget,
                UnitTargetType.OpposingFactionOnly => opposingFaction,
                _ => false,
            };
        }
    }
}
