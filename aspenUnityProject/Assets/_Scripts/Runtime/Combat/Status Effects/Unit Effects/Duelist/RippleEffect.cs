using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Status_Effects.Tile_Effects;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class RippleEffect : StatBuffEffect
    {
        public override BuffType BuffType => BuffType.Buff;

        [SerializeField] private Element _basicAttackElement;

        public RippleEffect()
        {
            DisplayName = "Ripple";
        }

        private protected override void ApplyEffect()
        {
            base.ApplyEffect();
            Owner.OnAbilityStartedCasting += OnAbilityStartedCasting;
        }

        private protected override void RemoveEffect()
        {
            Owner.OnAbilityStartedCasting -= OnAbilityStartedCasting;
            base.RemoveEffect();
        }

        private void OnAbilityStartedCasting(ExecuteAbilityState state)
        {
            if (!ReferenceEquals(state.Cause.SourceAbility, Owner.Suit.EquippedClassData.BasicAttackAbility.Object))
                return;

            var basicAttackEffects = state.ResolvedAbility.EffectGroups
                .SelectMany(group => group.AllTileEffects)
                .OfType<BasicAttackWithUnitTileEffect>();
            foreach (var effect in basicAttackEffects)
                effect.SetElement(_basicAttackElement);
        }

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            values["attackElement"] = _basicAttackElement;
            return values;
        }
    }
}
