using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public class DefendEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;

        [SerializeField, Min(1f)] private float _speedMultiplier = 1.2f;
        [SerializeField, Min(0)] private int _onHitEnergyRegen = 1;

        private protected override void OnApply()
        {
            Owner.OnPrepareForTurn += OnPrepareForTurn;
            CombatManager.OnUnitDamaged += OnUnitDamaged;
            CombatManager.TurnQueue.SpeedUpNextTurn(Owner, _speedMultiplier);
        }

        private protected override void OnStack(StatusEffect<Unit> effect, CombatCause cause)
        {
            DefendEffect incoming = (DefendEffect)effect;
            CombatManager.TurnQueue.ChangeNextTurnSpeedMultiplier(Owner, _speedMultiplier, incoming._speedMultiplier);
            _speedMultiplier = incoming._speedMultiplier;
            _onHitEnergyRegen = incoming._onHitEnergyRegen;
        }

        private void OnPrepareForTurn()
        {
            RemoveSelfFromOwner();
        }

        private void OnUnitDamaged(ResolvedDamageResult damage)
        {
            if (!ReferenceEquals(damage.Target, Owner))
                return;

            Owner.Suit.RegenerateEnergy(_onHitEnergyRegen);
        }

        public override void OnRemove()
        {
            Owner.OnPrepareForTurn -= OnPrepareForTurn;
            CombatManager.OnUnitDamaged -= OnUnitDamaged;
        }
    }
}
