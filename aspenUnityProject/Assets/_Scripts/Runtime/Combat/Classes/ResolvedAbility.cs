using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Presentation;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Status_Effects.Tile_Effects;
using _Scripts.Runtime.Combat.Tile_Targeting_Strategies;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    /// <summary>
    /// Caster-specific ability configuration with independent runtime effect templates.
    /// </summary>
    public sealed class ResolvedAbility
    {
        public Ability Source { get; }
        public Unit Caster { get; }
        public AbilityPresentation AbilityPresentationPrefab => Source.AbilityPresentationPrefab;
        private float _accuracy;
        public float Accuracy => Mathf.Clamp01(_accuracy);
        public bool UseAccuracy { get; }

        public TileTargetingStrategy AimTargetingStrategy { get; private set; }
        public TileTargetingStrategy AreaTargetingStrategy { get; private set; }

        public bool UsesImpacts { get; }
        public IReadOnlyList<AbilityEffectsGroup> ImpactEffects { get; }
        public AbilityEffectsGroup CompleteEffects { get; }

        public IEnumerable<AbilityEffectsGroup> EffectGroups =>
            (UsesImpacts ? ImpactEffects.Append(CompleteEffects) : new[] { CompleteEffects })
            .Where(group => group != null);

        public bool HasCenterEffects => EffectGroups.Any(group => group.CenterTileEffects.Any(effect => effect != null));
        public bool HasAreaEffects => EffectGroups.Any(group => group.AreaTileEffects.Any(effect => effect != null));

        private ResolvedAbility(Unit caster, Ability source)
        {
            Source = source;
            Caster = caster;
            _accuracy = source.Accuracy;
            UseAccuracy = source.UseAccuracy;
            AimTargetingStrategy = source.AimTargetingStrategy;
            AreaTargetingStrategy = source.AreaTargetingStrategy;
            UsesImpacts = source.UsesImpacts;
            ImpactEffects = source.ImpactEffects.Select(group => group?.CreateRuntimeCopy()).ToList();
            CompleteEffects = source.CompleteEffects?.CreateRuntimeCopy();
        }

        /// <summary>
        /// Builds an independent resolved ability from its definition and the caster's active modifiers.
        /// </summary>
        public static ResolvedAbility Resolve(Unit caster, Ability source)
        {
            if (caster == null || source == null)
                return null;

            ResolvedAbility resolved = new(caster, source);
            foreach (IAbilityModifier modifier in caster.StatusEffects.Effects.OfType<IAbilityModifier>())
                modifier.ModifyAbility(resolved);

            return resolved;
        }

        public void SetAimTargetingStrategy(TileTargetingStrategy strategy)
        {
            AimTargetingStrategy = strategy;
        }

        public void AddAccuracy(float amount)
        {
            _accuracy += amount;
        }

        public void SetAreaTargetingStrategy(TileTargetingStrategy strategy)
        {
            AreaTargetingStrategy = strategy;
        }

        public bool IsMovementAbility()
        {
            return EffectGroups.SelectMany(group => group.CenterTileEffects).OfType<MoveCasterTileEffect>().Any();
        }

        public IReadOnlyList<Tile> GetAimCandidates()
        {
            return AimTargetingStrategy == null
                ? Array.Empty<Tile>()
                : AimTargetingStrategy.GetCandidateTiles(Caster);
        }

        public bool CanAimAt(Tile tile)
        {
            if (tile == null || AimTargetingStrategy?.IsTileTargetable(Caster, tile) != true)
                return false;

            return !IsMovementAbility() || MoveCasterTileEffect.CanMove(Caster, tile);
        }

        /// <summary>
        /// Returns the targeted area tiles, excluding the aimed tile.
        /// </summary>
        public IReadOnlyList<Tile> GetAreaTiles(Tile centerTile)
        {
            if (centerTile == null || AreaTargetingStrategy == null)
                return Array.Empty<Tile>();

            return AreaTargetingStrategy.GetCandidateTiles(Caster, centerTile)
                .Where(tile => tile != centerTile && AreaTargetingStrategy.IsTileTargetable(Caster, centerTile, tile))
                .Distinct()
                .ToList();
        }
    }
}
