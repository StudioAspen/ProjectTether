using System.Collections.Generic;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public abstract class TurnDurationStatusEffect : StatusEffect<Unit>
    {
        private enum ExpirationTiming
        {
            StartOfTurn = 0,
            EndOfTurn = 1
        }

        public override bool AllowMultiple => false;
        
        [SerializeField] private bool _isInfinite;

        [SerializeField, Min(1), HideIf(nameof(_isInfinite))] private int _duration = 1;
        [SerializeField, HideIf(nameof(_isInfinite))] private ExpirationTiming _expirationTiming = ExpirationTiming.StartOfTurn;

        public bool IsInfinite => _isInfinite;
        public int RemainingTurns { get; private set; }

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            int remainingTurns = RemainingTurns;
            if (Owner == null && !IsInfinite)
                remainingTurns = Mathf.Max(1, _duration);

            values["isInfinite"] = IsInfinite;
            values["remainingTurns"] = remainingTurns;
            return values;
        }

        private bool _countCurrentTurnAtEnd;

        private protected TurnDurationStatusEffect(bool isInfinite = false)
        {
            _isInfinite = isInfinite;
        }

        private protected sealed override void OnApply()
        {
            ResetDuration();
            Owner.OnPrepareForTurn += OnPrepareForTurn;
            CombatManager.OnTurnEnd += OnTurnEnd;

            ApplyEffect();
        }

        public sealed override void OnRemove()
        {
            Owner.OnPrepareForTurn -= OnPrepareForTurn;
            CombatManager.OnTurnEnd -= OnTurnEnd;

            RemoveEffect();
        }

        private void OnPrepareForTurn()
        {
            OnOwnerTurnPreparing();

            if (_isInfinite)
                return;

            if (_expirationTiming == ExpirationTiming.EndOfTurn)
                _countCurrentTurnAtEnd = true;
            else
                DecrementDuration();
        }

        private void OnTurnEnd(Unit unit)
        {
            if (!ReferenceEquals(unit, Owner) || !_countCurrentTurnAtEnd)
                return;

            _countCurrentTurnAtEnd = false;
            DecrementDuration();
        }

        private void DecrementDuration()
        {
            RemainingTurns--;

            if (RemainingTurns <= 0)
                RemoveSelfFromOwner();
        }

        private protected override void OnStack(StatusEffect<Unit> effect, CombatCause cause)
        {
            var incoming = (TurnDurationStatusEffect)effect;

            _isInfinite = incoming._isInfinite;
            _duration = incoming._duration;
            _expirationTiming = incoming._expirationTiming;
            ResetDuration();
        }

        private void ResetDuration()
        {
            RemainingTurns = _isInfinite ? 0 : Mathf.Max(1, _duration);
            // An effect applied or refreshed during its owner's turn starts counting on the next turn.
            _countCurrentTurnAtEnd = false;
        }

        private protected virtual void ApplyEffect() { }

        private protected virtual void RemoveEffect() { }

        private protected virtual void OnOwnerTurnPreparing() { }
    }
}
