using System.Collections.Generic;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Status_Effects.Terrains;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tiles
{
    public class Tile : IStatusEffectOwner<Tile>, IStatusEffectSource
    {
        public readonly CombatManager CombatManager;
        public readonly Vector3Int CubeCoordinates;
        
        private List<Unit> _units = new();
        public IReadOnlyList<Unit> Units => _units;
        
        public Faction CurrentFaction { get; private set; }

        /// <summary>
        /// Override that controls whether units can be added to this tile
        /// </summary>
        public bool IsUnitAcceptanceOverridden { get; private set; }
        
        public StatusEffectContainer<Tile> StatusEffects { get; private set; }

        private TerrainSO _terrain;

        public Tile(CombatManager combatManager, Vector3Int cubeCoordinates, TerrainSO terrain)
        {
            CombatManager = combatManager;
            CubeCoordinates = cubeCoordinates;
            
            StatusEffects = new StatusEffectContainer<Tile>(this);
            if (terrain != null)
                _terrain = StatusEffects.ApplyStatusEffect(terrain, this);
        }

        public void Dispose()
        {
            foreach (Unit unit in _units)
                unit.Dispose();

            StatusEffects.Dispose();
            _terrain = null;
        }

        /// <summary>
        /// Adds a unit if this tile has capacity and is neutral or matches the unit's faction.
        /// Sets this tile's faction to the added unit's faction on success.
        /// </summary>
        /// <param name="unit">The unit to add to this tile.</param>
        /// <returns>True if the unit was added, or false if the tile is full or has an incompatible faction.</returns>
        public bool TryAddUnit(Unit unit)
        {
            if (IsUnitAcceptanceOverridden)
                return false;
            
            if (CurrentFaction != Faction.Neutral && CurrentFaction != unit.Data.Faction)
                return false;
            
            if (_units.Count >= EncounterDataSO.TileMaxUnits)
                return false;

            unit.SetTile(this);
            _units.Add(unit);
            
            CurrentFaction = unit.Data.Faction;
            return true;
        }

        /// <summary>
        /// Removes the supplied unit from this tile's unit list if present.
        /// Resets this tile's faction to neutral when no units remain.
        /// </summary>
        /// <param name="unit">The unit to remove from this tile.</param>
        public void RemoveUnit(Unit unit)
        {
            _units.Remove(unit);
            
            if(_units.Count == 0)
                CurrentFaction = Faction.Neutral;
        }
        
        /// <summary>
        /// Attempts to add the unit to the target tile, then removes it from this tile if accepted.
        /// Leaves this tile's unit list unchanged if the target tile rejects the unit.
        /// </summary>
        /// <param name="unit">The unit to transfer from this tile.</param>
        /// <param name="targetTile">The tile that should receive the unit.</param>
        /// <returns>Whether the move was successful</returns>
        public bool MoveUnit(Unit unit, Tile targetTile)
        {
            if (targetTile == this)
                return false;
            
            if (!targetTile.TryAddUnit(unit))
                return false;
            
            RemoveUnit(unit);
            unit.NotifyMove(targetTile);
            return true;
        }

        public void OverrideUnitAcceptance(bool isUnitAcceptanceOverridden)
        {
            IsUnitAcceptanceOverridden = isUnitAcceptanceOverridden;
        }
    }
}
