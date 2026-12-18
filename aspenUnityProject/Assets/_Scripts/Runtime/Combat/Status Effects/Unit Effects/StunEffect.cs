using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public class StunEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;

        private bool _hasSkippedTurn;

        private protected override void OnApply()
        {
            _hasSkippedTurn = false;
            Owner.OnTurnSkipped += OnTurnSkipped;
            Owner.OnTurnEnd += OnTurnEnd;
        }

        private protected override void OnStack(StatusEffect<Unit> effect, IStatusEffectSource source)
        {
            // Keep one pending skip, including when the current turn has already been skipped.
        }

        private void OnTurnSkipped()
        {
            _hasSkippedTurn = true;
        }

        private void OnTurnEnd()
        {
            if (_hasSkippedTurn)
                RemoveSelfFromOwner();
        }

        public override void OnRemove()
        {
            Owner.OnTurnSkipped -= OnTurnSkipped;
            Owner.OnTurnEnd -= OnTurnEnd;
        }
    }
}
