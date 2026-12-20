using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public abstract class TurnDurationStatusEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;
        
        [SerializeField] private bool _isInfinite;

        [SerializeField, Min(1), HideIf(nameof(_isInfinite))] private int _duration = 1;

        public bool IsInfinite => _isInfinite;
        public int RemainingTurns { get; private set; }

        private protected TurnDurationStatusEffect(bool isInfinite = false)
        {
            _isInfinite = isInfinite;
        }

        private protected sealed override void OnApply()
        {
            RemainingTurns = _isInfinite ? 0 : Mathf.Max(1, _duration);
            Owner.OnPrepareForTurn += OnPrepareForTurn;

            ApplyEffect();
        }

        public sealed override void OnRemove()
        {
            Owner.OnPrepareForTurn -= OnPrepareForTurn;

            RemoveEffect();
        }

        private void OnPrepareForTurn()
        {
            OnOwnerTurnPreparing();

            if (_isInfinite)
                return;

            RemainingTurns--;

            if (RemainingTurns <= 0)
                RemoveSelfFromOwner();
        }

        private protected override void OnStack(StatusEffect<Unit> effect, CombatCause cause)
        {
            var incoming = (TurnDurationStatusEffect)effect;

            _isInfinite = incoming._isInfinite;
            _duration = incoming._duration;
            RemainingTurns = _isInfinite ? 0 : Mathf.Max(1, _duration);
        }

        private protected virtual void ApplyEffect() { }

        private protected virtual void RemoveEffect() { }

        private protected virtual void OnOwnerTurnPreparing() { }
    }
}
