using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Status_Effects.Tile_Effects;
using _Scripts.Runtime.Combat.Tile_Targeting_Strategies;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class WideCoveragePassiveEffect : StatusEffect<Unit>, IAbilityModifier
    {
        public override bool AllowMultiple => false;
        public override bool IsStackable => false;

        [SerializeField, Min(0f)] private float _areaPowerMultiplier = 0.5f;
        [SerializeField, Min(0f)] private float _energyRegenMultiplier = 1.5f;
        [SerializeReference] private TileTargetingStrategy _areaTargetingStrategy;

        public WideCoveragePassiveEffect()
        {
            DisplayName = "Wide Coverage";
        }

        private protected override void OnApply() { }
        public override void OnRemove() { }

        public void ModifyAbility(ResolvedAbility ability)
        {
            AbilityReference basicAttack = Owner.Suit.EquippedClassData.BasicAttackAbility;
            if (basicAttack == null || !ReferenceEquals(ability.Source, basicAttack.Object))
                return;

            foreach (AbilityEffectsGroup group in ability.EffectGroups)
            {
                foreach (BasicAttackWithUnitTileEffect attack in group.CenterTileEffects.OfType<BasicAttackWithUnitTileEffect>())
                {
                    BasicAttackWithUnitTileEffect areaAttack = attack.GetRuntimeInstance<BasicAttackWithUnitTileEffect>();
                    areaAttack.SetPowerMultiplier(areaAttack.PowerMultiplier * _areaPowerMultiplier);
                    group.AddAreaTileEffect(areaAttack);
                }

                foreach (RegenerateEnergyEffect regeneration in group.SelfUnitEffects.OfType<RegenerateEnergyEffect>())
                    regeneration.SetPercentMultiplier(regeneration.PercentMultiplier * _energyRegenMultiplier);
            }

            ability.SetAreaTargetingStrategy(_areaTargetingStrategy);
        }

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            values["areaPowerMultiplier"] = _areaPowerMultiplier;
            values["energyRegenBonus"] = _energyRegenMultiplier - 1f;
            return values;
        }
    }
}
