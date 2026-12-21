using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Presentation;
using _Scripts.Runtime.Combat.Tile_Targeting_Strategies;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    [System.Serializable]
    public class Ability
    {
        private Ability _sourceAbility;
        public Ability SourceAbility => _sourceAbility ?? this;

        [field: SerializeField, FoldoutGroup("Display")] public string DisplayName { get; private set; } = "New Ability";

        [field: SerializeField, Min(0), FoldoutGroup("Cost")] public int EnergyCost { get; private set; } = 1;
        [field: SerializeField, Min(0), FoldoutGroup("Cost")] public int CapacityCost { get; private set; } = 1;
        
        [field: SerializeField, Min(0), MaxValue(1f), FoldoutGroup("Accuracy")] public float Accuracy { get; private set; } = 1f;
        
        /// <summary>
        /// Determines the tiles the caster can aim the ability at.
        /// </summary>
        [field: SerializeReference, FoldoutGroup("Targeting")]
        public TileTargetingStrategy AimTargetingStrategy { get; private set; } = new RangeTargetingStrategy(TileTargetingStrategy.UnitTargetType.Any, 1);

        /// <summary>
        /// Determines the area with the aimed tile as its origin.
        /// </summary>
        [field: SerializeReference, FoldoutGroup("Targeting")]
        public TileTargetingStrategy AreaTargetingStrategy { get; private set; } = new RangeTargetingStrategy(TileTargetingStrategy.UnitTargetType.Any, 0);
        
        /// <summary>
        /// Resolves tiles in the selected area, excluding the center tile.
        /// </summary>
        public IReadOnlyList<Tile> GetAreaTiles(Unit caster, Tile centerTile)
        {
            if (caster == null || centerTile == null || AreaTargetingStrategy == null)
                return System.Array.Empty<Tile>();

            return AreaTargetingStrategy.GetCandidateTiles(caster, centerTile)
                .Where(tile => tile != null && tile != centerTile && AreaTargetingStrategy.IsTileTargetable(caster, centerTile, tile))
                .Distinct()
                .ToList();
        }
        
        [field: SerializeField, FoldoutGroup("Effects")] public AbilityPresentation AbilityPresentationPrefab { get; private set; }
        [field: SerializeField, FoldoutGroup("Effects")] public AbilityEffectsGroup CompleteEffects { get; private set; } = new();
        [field: SerializeField, FoldoutGroup("Effects")] public bool UsesImpacts { get; private set; }
        [SerializeField, ShowIf("UsesImpacts"), FoldoutGroup("Effects")] private List<AbilityEffectsGroup> _impactEffects = new();
        public IReadOnlyList<AbilityEffectsGroup> ImpactEffects => _impactEffects;

        public IEnumerable<AbilityEffectsGroup> EffectGroups => UsesImpacts ? _impactEffects.Append(CompleteEffects) : new[] { CompleteEffects };

        /// <summary>
        /// Creates a per-cast ability with its own effect groups and effect templates,
        /// retaining the source ability for equipment validation.
        /// </summary>
        internal Ability CreateCastInstance()
        {
            Ability instance = (Ability)MemberwiseClone();
            instance._sourceAbility = SourceAbility;
            instance.CompleteEffects = CompleteEffects?.CreateCastInstance();
            instance._impactEffects = _impactEffects.Select(group => group?.CreateCastInstance()).ToList();
            return instance;
        }
        
        public static bool CanCastAbility(Unit unit, Tile tile, Ability ability, bool requireFullCost = true)
        {
            if (unit == null || tile == null || ability == null)
                return false;

            if (unit.Health.IsDead || unit.IsStunned)
                return false;

            return ability.AimTargetingStrategy.IsTileTargetable(unit, tile) &&
                   unit.Suit.CanUseAbility(ability, requireFullCost);
        }

        public static bool TryConsumeEnergy(Unit caster, Tile targetTile, Ability ability, bool requireFullCost = true)
        {
            if (!CanCastAbility(caster, targetTile, ability, requireFullCost))
                return false;

            return caster.Suit.TryConsumeAbilityCost(ability, requireFullCost);
        }
    }
}
