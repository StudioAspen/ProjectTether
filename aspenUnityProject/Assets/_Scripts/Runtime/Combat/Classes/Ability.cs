using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Presentation;
using _Scripts.Runtime.Combat.Status_Effects;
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
        
        [System.Serializable]
        public class EffectsGroup
        {
            [SerializeField] private List<StatusEffectReference<Tile>> _tileEffects = new();
            public IEnumerable<StatusEffect<Tile>> TileEffects => _tileEffects.Select(reference =>
                reference?.HasValue == true ? reference.Object : null);
            [SerializeField] private List<StatusEffectReference<Unit>> _selfUnitEffects = new();
            public IEnumerable<StatusEffect<Unit>> SelfUnitEffects => _selfUnitEffects.Select(reference =>
                reference?.HasValue == true ? reference.Object : null);

            public EffectsGroup(IEnumerable<StatusEffectReference<Tile>> tileEffectReferences,
                IEnumerable<StatusEffectReference<Unit>> selfUnitEffectReferences)
            {
                _tileEffects.AddRange(tileEffectReferences);
                _selfUnitEffects.AddRange(selfUnitEffectReferences);
            }

            public EffectsGroup CreateCastInstance()
            {
                return new EffectsGroup(
                    TileEffects.Select(effect => new StatusEffectReference<Tile>(
                        effect?.GetRuntimeInstance<StatusEffect<Tile>>())),
                    SelfUnitEffects.Select(effect => new StatusEffectReference<Unit>(
                        effect?.GetRuntimeInstance<StatusEffect<Unit>>())));
            }
            
            public void ApplyEffectsGroup(Unit caster, Tile targetTile, CombatCause cause)
            {
                foreach (var effect in TileEffects)
                    targetTile.StatusEffects.ApplyStatusEffect(effect, cause);

                foreach (var effect in SelfUnitEffects)
                    caster.StatusEffects.ApplyStatusEffect(effect, cause);
            }
        }
        
        [field: SerializeField, FoldoutGroup("Effects")] public AbilityPresentation AbilityPresentationPrefab { get; private set; }
        [field: SerializeField, FoldoutGroup("Effects")] public EffectsGroup CompleteEffects { get; private set; }
        [field: SerializeField, FoldoutGroup("Effects")] public bool UsesImpacts { get; private set; }
        [SerializeField, ShowIf("UsesImpacts"), FoldoutGroup("Effects")] private List<EffectsGroup> _impactEffects = new();
        public IReadOnlyList<EffectsGroup> ImpactEffects => _impactEffects;

        public IEnumerable<EffectsGroup> EffectGroups => UsesImpacts ? _impactEffects.Append(CompleteEffects) : new[] { CompleteEffects };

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
