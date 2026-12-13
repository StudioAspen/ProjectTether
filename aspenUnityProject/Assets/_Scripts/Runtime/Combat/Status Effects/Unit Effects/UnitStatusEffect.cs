using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    public abstract class UnitStatusEffect : StatusEffectSO<Unit>
    {
        private bool _isSubscribedToEvents = false;

        private protected override void OnInit()
        {
            if (_isSubscribedToEvents)
                return;

            Owner.OnTurnStart += OnTurnStart;
            Owner.OnTurnEnd += OnTurnEnd;
            Owner.OnMove += OnMove;
            Owner.OnBasicAttack += OnBasicAttack;
            Owner.OnDamageTaken += OnDamageTaken;
            Owner.OnHeal += OnHeal;

            _isSubscribedToEvents = true;
        }

        public override void OnRemove()
        {
            UnsubscribeFromEvents();
            OnRemoved();
        }

        private void OnDestroy()
        {
            // Owner teardown can destroy effects without invoking OnRemove.
            UnsubscribeFromEvents();
        }

        private void UnsubscribeFromEvents()
        {
            if (!_isSubscribedToEvents)
                return;

            Owner.OnTurnStart -= OnTurnStart;
            Owner.OnTurnEnd -= OnTurnEnd;
            Owner.OnMove -= OnMove;
            Owner.OnBasicAttack -= OnBasicAttack;
            Owner.OnDamageTaken -= OnDamageTaken;
            Owner.OnHeal -= OnHeal;

            _isSubscribedToEvents = false;
        }

        private protected abstract void OnRemoved();

        private protected virtual void OnTurnStart() { }
        private protected virtual void OnTurnEnd() { }
        private protected virtual void OnMove((Tile previousTile, Tile newTile) move) { }
        private protected virtual void OnBasicAttack((DamageResult result, Unit target) attack) { }
        private protected virtual void OnDamageTaken(
            (DamageResult result, IStatusEffectSource source) damage) { }
        private protected virtual void OnHeal(
            (int healAmount, IStatusEffectSource source) heal) { }
    }
}
