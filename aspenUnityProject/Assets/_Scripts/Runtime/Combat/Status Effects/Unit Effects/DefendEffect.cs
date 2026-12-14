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
            Owner.OnDamageTaken += OnDamageTaken;
            Owner.CombatManager.TurnQueue.SpeedUpNextTurn(Owner, _speedMultiplier);
        }

        protected override void OnStack(StatusEffect<Unit> effect, IStatusEffectSource source)
        {
            DefendEffect incoming = (DefendEffect)effect;
            Owner.CombatManager.TurnQueue.ChangeNextTurnSpeedMultiplier(Owner, _speedMultiplier, incoming._speedMultiplier);
            _speedMultiplier = incoming._speedMultiplier;
            _onHitEnergyRegen = incoming._onHitEnergyRegen;
        }

        private void OnPrepareForTurn()
        {
            RemoveSelfFromOwner();
        }

        private void OnDamageTaken((DamageResult result, IStatusEffectSource source) damage)
        {
            Owner.Suit.RegenerateEnergy(_onHitEnergyRegen);
        }

        public override void OnRemove()
        {
            Owner.OnPrepareForTurn -= OnPrepareForTurn;
            Owner.OnDamageTaken -= OnDamageTaken;
        }
    }
}
