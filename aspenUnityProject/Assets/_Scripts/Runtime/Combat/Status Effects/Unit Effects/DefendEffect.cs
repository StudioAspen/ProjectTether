using System.Collections.Generic;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public class DefendEffect : TurnDurationStatusEffect, IHasBuffType
    {
        public BuffType BuffType => BuffType.Buff;

        [SerializeField, Min(1f)] private float _speedMultiplier = 1.2f;
        [SerializeField, Min(0)] private int _onHitEnergyRegen = 1;

        private float _pendingSpeedMultiplier;

        public DefendEffect()
        {
            DisplayName = "Defend";
        }

        private protected override void ApplyEffect()
        {
            CombatManager.OnUnitDamaged += OnUnitDamaged;
            CombatManager.TurnQueue.SpeedUpNextTurn(Owner, _speedMultiplier);
            _pendingSpeedMultiplier = _speedMultiplier;
        }

        private protected override void OnStack(StatusEffect<Unit> effect, CombatCause cause)
        {
            base.OnStack(effect, cause);
            DefendEffect incoming = (DefendEffect)effect;
            CombatManager.TurnQueue.ChangeNextTurnSpeedMultiplier(Owner, _pendingSpeedMultiplier, incoming._speedMultiplier);
            _speedMultiplier = incoming._speedMultiplier;
            _onHitEnergyRegen = incoming._onHitEnergyRegen;
            _pendingSpeedMultiplier = _speedMultiplier;
        }

        private protected override void OnOwnerTurnPreparing()
        {
            // The accelerated turn has been consumed, even if the effect lasts longer.
            _pendingSpeedMultiplier = 1f;
        }

        private void OnUnitDamaged(ResolvedDamageResult damage)
        {
            if (!ReferenceEquals(damage.Target, Owner))
                return;

            Owner.RegenerateEnergy(_onHitEnergyRegen);
        }

        private protected override void RemoveEffect()
        {
            CombatManager.OnUnitDamaged -= OnUnitDamaged;
        }

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            float pendingMultiplier = _pendingSpeedMultiplier;
            if (Owner == null)
                pendingMultiplier = _speedMultiplier;

            values["speedBonus"] = pendingMultiplier - 1f;
            values["energyOnHit"] = _onHitEnergyRegen;
            return values;
        }
    }
}
