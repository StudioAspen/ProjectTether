using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class BogyuHeAssaultPassiveEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;
        public override bool IsStackable => false;

        [SerializeField] private AssaultStanceEffect _assaultStanceEffect;
        [SerializeField] private BogyuStanceEffect _bogyuStanceEffect;

        private StatusEffect<Unit> _currentStanceEffectInstance;

        public BogyuHeAssaultPassiveEffect()
        {
            DisplayName = "Bōgyu Hé Assault";
        }

        private protected override void OnApply()
        {
            Owner.OnAbilityStartedCasting += OnAbilityStartedCasting;
            ChangeStance(_assaultStanceEffect);
        }

        public override void OnRemove()
        {
            Owner.OnAbilityStartedCasting -= OnAbilityStartedCasting;
        }

        private void OnAbilityStartedCasting(ExecuteAbilityState abilityState)
        {
            if (!abilityState.Cause.IsOriginal)
                return;

            ResolvedAbility ability = abilityState.ResolvedAbility;
            Faction faction = Owner.Data.Faction;

            // An area-only cast can use a friendly tile as its targeting center.
            bool targetsCenter = ability.HasCenterEffects || !ability.HasAreaEffects;
            bool isAssault = (targetsCenter && abilityState.Tile.CurrentFaction != faction) ||
                             (ability.HasAreaEffects && abilityState.AreaTiles.Any(tile => tile.CurrentFaction != faction));

            ChangeStance(isAssault ? _assaultStanceEffect : _bogyuStanceEffect);
        }

        private void ChangeStance(StatusEffect<Unit> stanceEffect)
        {
            // Check by type since param is a template and not runtime instance
            if (_currentStanceEffectInstance != null && _currentStanceEffectInstance.GetType() == stanceEffect.GetType())
                return;

            if (_currentStanceEffectInstance != null)
            {
                Owner.StatusEffects.RemoveStatusEffect(_currentStanceEffectInstance);
                _currentStanceEffectInstance = null;
            }

            _currentStanceEffectInstance = Owner.StatusEffects.ApplyStatusEffect(stanceEffect, Cause);
        }

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            string currentStance = string.Empty;
            if (_currentStanceEffectInstance != null && _currentStanceEffectInstance.DisplayName != null)
                currentStance = _currentStanceEffectInstance.DisplayName;
            else if (_assaultStanceEffect != null && _assaultStanceEffect.DisplayName != null)
                currentStance = _assaultStanceEffect.DisplayName;

            values["currentStance"] = currentStance;
            return values;
        }
    }
}
