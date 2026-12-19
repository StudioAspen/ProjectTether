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
        [field: SerializeField, FoldoutGroup("Display")] public string DisplayName { get; private set; } = "New Ability";
        
        [SerializeField, HideInInspector] private bool _hideCosts;
        private bool ShowCosts => !_hideCosts;

        [field: SerializeField, Min(0), FoldoutGroup("Cost", VisibleIf = nameof(ShowCosts))] public int EnergyCost { get; private set; } = 1;
        [field: SerializeField, Min(0), FoldoutGroup("Cost", VisibleIf = nameof(ShowCosts))] public int CapacityCost { get; private set; } = 1;
        
        [field: SerializeReference, FoldoutGroup("Targeting")] public TileTargetingStrategy TargetingStrategy { get; private set; } = new RangeTargetingStrategy(TileTargetingStrategy.UnitTargetType.Any, 1);

        [System.Serializable]
        public class EffectsGroup
        {
            [SerializeField] private List<StatusEffectReference<Tile>> _tileEffects = new();
            public IEnumerable<StatusEffect<Tile>> TileEffects => _tileEffects.Select(reference => reference.Object);
            [SerializeField] private List<StatusEffectReference<Unit>> _selfUnitEffects = new();
            public IEnumerable<StatusEffect<Unit>> SelfUnitEffects => _selfUnitEffects.Select(reference => reference.Object);

            public EffectsGroup(List<StatusEffectReference<Tile>> tileEffectReferences,
                List<StatusEffectReference<Unit>> selfUnitEffectReferences)
            {
                _tileEffects.AddRange(tileEffectReferences);
                _selfUnitEffects.AddRange(selfUnitEffectReferences);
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


        public static bool CanCastAbility(Unit unit, Tile tile, Ability ability, bool requireFullCost = true)
        {
            return CanTargetAbility(unit, tile, ability) && unit.Suit.CanUseAbility(ability, requireFullCost);
        }
        
        private static bool CanTargetAbility(Unit unit, Tile tile, Ability ability)
        {
            if (unit == null || tile == null || ability == null)
                return false;

            if (unit.Health.IsDead || unit.IsStunned)
                return false;

            return ability.TargetingStrategy.IsTileTargetable(unit, tile);
        }

        public static bool TryConsumeEnergy(Unit caster, Tile targetTile, Ability ability, bool requireFullCost = true)
        {
            if (!CanTargetAbility(caster, targetTile, ability))
                return false;

            return caster.Suit.TryConsumeAbilityCost(ability, requireFullCost);
        }
    }
}
