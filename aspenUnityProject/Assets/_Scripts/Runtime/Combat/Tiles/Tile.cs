using System.Collections.Generic;
using _Scripts.Runtime.Combat.Encounter;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Terrains;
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
        /// Whether this tile is closed to arriving units
        /// </summary>
        public bool IsUnitAcceptanceBlocked { get; private set; }
        
        public StatusEffectContainer<Tile> StatusEffects { get; private set; }

        public TerrainSO Terrain { get; private set; }
        private readonly List<StatusEffect<Tile>> _terrainEffectInstances = new();
        
        public Tile(CombatManager combatManager, Vector3Int cubeCoordinates, TerrainSO terrain)
        {
            CombatManager = combatManager;
            CubeCoordinates = cubeCoordinates;
            
            StatusEffects = new StatusEffectContainer<Tile>(this);
            ApplyTerrain(terrain);
        }
        
        public void Dispose()
        {
            StatusEffects.Dispose();
            Terrain = null;
        }

        /// <summary>
        /// Checks whether this tile has room for the unit, allows its faction, and is open to arrivals.
        /// Use this to help show possible destinations before a move. It does not move the unit.
        /// Turn and movement rules still need to be checked separately.
        /// </summary>
        /// <param name="unit">The unit that would enter this tile.</param>
        /// <returns>True if the tile can take the unit; otherwise, false.</returns>
        public bool CanAcceptUnit(Unit unit)
        {
            if (IsUnitAcceptanceBlocked)
                return false;
            
            if (CurrentFaction != Faction.Neutral && CurrentFaction != unit.Data.Faction)
                return false;
            
            if (_units.Count >= EncounterDataSO.TileMaxUnits)
                return false;

            return true;
        }
        
        /// <summary>
        /// Places a unit on this tile if there is room, its faction is allowed, and arrivals are not blocked.
        /// Use this when setting up an encounter or adding a new unit to the battlefield.
        /// For a unit already on a tile, use TryTransferUnit on its current tile instead.
        /// </summary>
        /// <param name="unit">The unit to place on this tile.</param>
        /// <returns>True if the unit was placed; false if this tile cannot take it.</returns>
        public bool TryAddUnit(Unit unit)
        {
            if (!CanAcceptUnit(unit))
                return false;

            AddUnitUnchecked(unit);
            return true;
        }

        /// <summary>
        /// Records that the unit is on this tile and makes the tile share its faction.
        /// Used inside TryAddUnit and TryTransferUnit after their checks have passed.
        /// </summary>
        /// <param name="unit">The unit that has already been approved to enter this tile.</param>
        private void AddUnitUnchecked(Unit unit)
        {
            _units.Add(unit);
            unit.SetTile(this);
            
            CurrentFaction = unit.Data.Faction;
        }

        /// <summary>
        /// Takes the unit off this tile and clears its recorded location. An empty tile becomes neutral.
        /// Call this when a unit dies or as part of transferring it to another tile.
        /// If the unit is not on this tile, nothing changes.
        /// </summary>
        /// <param name="unit">The unit to take off this tile.</param>
        public void RemoveUnit(Unit unit)
        {
            if (!_units.Remove(unit))
                return;
            
            unit.SetTile(null);
            
            if(_units.Count == 0)
                CurrentFaction = Faction.Neutral;
        }
        
        public void TransferUnit(Unit unit, Tile destinationTile)
        {
            if (!CanTransferUnit(unit, destinationTile))
                return;
            
            RemoveUnit(unit);
            destinationTile.AddUnitUnchecked(unit);
        }

        public bool CanTransferUnit(Unit unit, Tile destinationTile)
        {
            if (destinationTile == this)
                return false;

            if (unit.Tile != this || !_units.Contains(unit)) // If unit isn't part of this tile
                return false;
            
            if (!destinationTile.CanAcceptUnit(unit))
                return false;

            return true;
        }

        /// <summary>
        /// Closes or reopens this tile to arriving units. Units already here stay where they are.
        /// Use this when you need to block entry or lift that block.
        /// </summary>
        /// <param name="isUnitAcceptanceBlocked">True to block arrivals, false to allow validated arrivals.</param>
        public void OverrideUnitAcceptance(bool isUnitAcceptanceBlocked)
        {
            IsUnitAcceptanceBlocked = isUnitAcceptanceBlocked;
        }

        public bool CanBeAttackedByFaction(Faction faction)
        {
            if (CurrentFaction == Faction.Neutral)
                return true;
            
            return CurrentFaction != faction;
        }

        public void ApplyTerrain(TerrainSO newTerrain)
        {
            foreach (var effect in _terrainEffectInstances)
                StatusEffects.RemoveStatusEffect(effect);
            _terrainEffectInstances.Clear();
            
            Terrain = newTerrain;
            if (newTerrain == null)
                return;
            
            foreach (var effect in newTerrain.TileEffects)
            {
                var effectInstance = StatusEffects.ApplyStatusEffect(effect, new TerrainCause(this));
                _terrainEffectInstances.Add(effectInstance);
            }
        }

        public string GetDisplayName()
        {
            return $"Tile {CubeCoordinates}";
        }
    }
}
