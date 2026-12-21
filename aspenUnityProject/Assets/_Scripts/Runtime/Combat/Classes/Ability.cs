using System.Collections.Generic;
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
        [field: SerializeField, FoldoutGroup("Display")] public string DisplayName { get; private set; } = "New Ability";

        [field: SerializeField, Min(0), FoldoutGroup("Cost")] public int EnergyCost { get; private set; } = 1;
        [field: SerializeField, Min(0), FoldoutGroup("Cost")] public int CapacityCost { get; private set; } = 1;
        
        [field: SerializeField, FoldoutGroup("Accuracy"), Tooltip("Disable for a guaranteed hit that ignores dodge.")]
        public bool UseAccuracy { get; private set; } = true;
        [field: SerializeField, Min(0), MaxValue(1f), FoldoutGroup("Accuracy"), ShowIf(nameof(UseAccuracy))]
        public float Accuracy { get; private set; } = 1f;
        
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

        [field: SerializeField, FoldoutGroup("Effects")] public AbilityPresentation AbilityPresentationPrefab { get; private set; }
        [field: SerializeField, FoldoutGroup("Effects")] public AbilityEffectsGroup CompleteEffects { get; private set; } = new();
        [field: SerializeField, FoldoutGroup("Effects")] public bool UsesImpacts { get; private set; }
        [SerializeField, ShowIf("UsesImpacts"), FoldoutGroup("Effects")] private List<AbilityEffectsGroup> _impactEffects = new();
        public IReadOnlyList<AbilityEffectsGroup> ImpactEffects => _impactEffects;

        public static bool CanCast(ResolvedAbility ability, Tile targetTile, bool requireFullCost = true)
        {
            if (ability == null || targetTile == null)
                return false;

            Unit caster = ability.Caster;
            return !caster.Health.IsDead && !caster.IsStunned && ability.CanAimAt(targetTile) &&
                   caster.CanUseAbility(ability.Source, requireFullCost);
        }

        public static bool TryConsumeEnergy(ResolvedAbility ability, Tile targetTile, bool requireFullCost = true)
        {
            if (!CanCast(ability, targetTile, requireFullCost))
                return false;

            return ability.Caster.TryConsumeAbilityCost(ability.Source, requireFullCost);
        }
    }
}
