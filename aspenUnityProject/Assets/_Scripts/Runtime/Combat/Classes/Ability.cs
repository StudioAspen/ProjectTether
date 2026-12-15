using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Status_Effects.Tile_Effects;
using _Scripts.Runtime.Combat.Status_Effects.Unit_Effects;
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
        
        [SerializeField, FoldoutGroup("Effects")] private List<StatusEffectReference<Tile>> _tileEffects = new();
        public IEnumerable<StatusEffect<Tile>> TileEffects => _tileEffects.Select(reference => reference.Object);
        [SerializeField, FoldoutGroup("Effects")] private List<StatusEffectReference<Unit>> _selfUnitEffects = new();
        public IEnumerable<StatusEffect<Unit>> SelfUnitEffects => _selfUnitEffects.Select(reference => reference.Object);

        public static Ability GetDefaultBasicAttackAbility()
        {
            Ability ability = new Ability();
            ability.DisplayName = "Basic Attack";
            ability._hideCosts = true;
            ability.EnergyCost = 0;
            ability.CapacityCost = 0;
            
            ability.TargetingStrategy = new RangeTargetingStrategy(TileTargetingStrategy.UnitTargetType.OpposingFactionAndNeutral, 1);
            
            ability._tileEffects.Add(new StatusEffectReference<Tile>(new BasicAttackWithUnitTileEffect()));
            ability._selfUnitEffects.Add(new StatusEffectReference<Unit>(new RegenerateEnergyEffect()));

            return ability;
        }

        public static Ability GetDefaultDefendAbility()
        {
            Ability ability = new Ability();
            ability.DisplayName = "Defend";
            ability._hideCosts = true;
            ability.EnergyCost = 0;
            ability.CapacityCost = 0;
            ability.TargetingStrategy = new RangeTargetingStrategy(TileTargetingStrategy.UnitTargetType.Any, 0);
            ability._selfUnitEffects.Add(new StatusEffectReference<Unit>(new DefendEffect()));

            return ability;
        }

        public static bool CanCastAbility(Unit unit, Tile tile, Ability ability)
        {
            return CanTargetAbility(unit, tile, ability) && unit.Suit.CanUseAbility(ability);
        }
        
        private static bool CanTargetAbility(Unit unit, Tile tile, Ability ability)
        {
            if (unit == null || tile == null || ability == null)
                return false;

            if (unit.Health.IsDead || unit.IsStunned)
                return false;

            return ability.TargetingStrategy.IsTileTargetable(unit, tile);
        }

        public static bool TryCommit(Unit caster, Tile targetTile, Ability ability)
        {
            if (!CanTargetAbility(caster, targetTile, ability))
                return false;

            return caster.Suit.TryConsumeAbilityCost(ability);
        }
        
        public static void ApplyCommittedEffects(Unit caster, Tile targetTile, Ability ability)
        {
            foreach (var effect in ability.TileEffects)
                targetTile.StatusEffects.ApplyStatusEffect(effect, caster);

            foreach (var effect in ability.SelfUnitEffects)
                caster.StatusEffects.ApplyStatusEffect(effect, caster);
        }
        
        public static bool TryResolve(Unit caster, Tile targetTile, Ability ability)
        {
            if (!TryCommit(caster, targetTile, ability))
                return false;
            
            ApplyCommittedEffects(caster, targetTile, ability);
            return true;
        }
    }
}
