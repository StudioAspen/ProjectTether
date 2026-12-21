using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public class StunEffect : StatusEffect<Unit>, IHasBuffType
    {
        public BuffType BuffType => BuffType.Debuff;
        public override bool AllowMultiple => false;

        private bool _hasSkippedTurn;

        public StunEffect()
        {
            DisplayName = "Stun";
        }

        private protected override void OnApply()
        {
            _hasSkippedTurn = false;
            Owner.OnTurnSkipped += OnTurnSkipped;
            CombatManager.OnTurnEnd += OnTurnEnd;
        }

        private protected override void OnStack(StatusEffect<Unit> effect, CombatCause cause)
        {
            // Keep one pending skip, including when the current turn has already been skipped.
        }

        private void OnTurnSkipped()
        {
            _hasSkippedTurn = true;
        }

        private void OnTurnEnd(Unit unit)
        {
            if (!ReferenceEquals(unit, Owner))
                return;

            if (_hasSkippedTurn)
                RemoveSelfFromOwner();
        }

        public override void OnRemove()
        {
            Owner.OnTurnSkipped -= OnTurnSkipped;
            CombatManager.OnTurnEnd -= OnTurnEnd;
        }
    }
}
