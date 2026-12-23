using System.Collections.Generic;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Skirmisher
{
    [System.Serializable]
    public class NimbleStrikesPassiveEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;
        public override bool IsStackable => false;

        [SerializeField, Min(0)] private int _startingNimbleStacks = 2;
        [SerializeField] private StatusEffectAssetSO<Unit> _nimbleEffect;

        public NimbleStrikesPassiveEffect()
        {
            DisplayName = "Nimble Strikes";
        }

        private protected override void OnApply()
        {
            CombatManager.OnUnitDamaged += OnUnitDamaged;

            ApplyStartingNimbleStacks();
        }

        public override void OnRemove()
        {
            CombatManager.OnUnitDamaged -= OnUnitDamaged;
            Owner.StatusEffects.RemoveStatusEffect(Owner.StatusEffects.GetEffect<NimbleEffect>());
        }

        private void ApplyStartingNimbleStacks()
        {
            for (int i = 0; i < _startingNimbleStacks; i++)
                ApplyNimbleStack();
        }

        private void ApplyNimbleStack()
        {
            if (_nimbleEffect != null && _nimbleEffect.Object is NimbleEffect nimbleEffect)
                Owner.StatusEffects.ApplyStatusEffect(nimbleEffect, Cause);
        }

        private void OnUnitDamaged(ResolvedDamageResult result)
        {
            if (result.AppliedDamage <= 0)
                return;

            HandleSuccessfulAttack(result);
            HandleGettingHit(result);
        }

        private void HandleSuccessfulAttack(ResolvedDamageResult result)
        {
            if (result.Cause.Source is not Unit attacker)
                return;

            if (!ReferenceEquals(attacker, Owner))
                return;

            ApplyNimbleStack();
        }

        private void HandleGettingHit(ResolvedDamageResult result)
        {
            if (!ReferenceEquals(result.Target, Owner))
                return;

            NimbleEffect nimble = Owner.StatusEffects.GetEffect<NimbleEffect>();
            if (nimble != null)
                nimble.RemoveStack();
        }

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            values["startingStacks"] = _startingNimbleStacks;
            values["strengthPerStack"] = 0f;
            values["dodgePerStack"] = 0f;
            if (_nimbleEffect != null && _nimbleEffect.Object is NimbleEffect nimble)
            {
                values["strengthPerStack"] = nimble.StrengthBonusPerStack;
                values["dodgePerStack"] = nimble.DodgeBonusPerStack;
            }

            return values;
        }
    }
}
