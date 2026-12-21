using System;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public class Health
    {
        private readonly BuffableFloat _healthStat;
        private readonly int _healthPerStatPoint;
        public int MaxValue => Mathf.Max(0, Mathf.RoundToInt(_healthStat.GetFloatValue() * _healthPerStatPoint));
        public int CurrentValue { get; private set; }
        
        public bool IsDead { get; private set; }
        
        /// <summary>
        /// Invoked when health reaches zero.
        /// </summary>
        public event Action OnDeath = delegate { };
        /// <summary>
        /// Invoked when damage is applied, with the actual health lost.
        /// </summary>
        public event Action<int> OnDamaged = delegate { };
        /// <summary>
        /// Invoked when healing is applied, with the requested healing amount.
        /// </summary>
        public event Action<int> OnHeal = delegate { };

        public Health(BuffableFloat healthStat, int healthPerStatPoint)
        {
            _healthStat = healthStat;
            _healthPerStatPoint = healthPerStatPoint;
            CurrentValue = MaxValue;
        }

        /// <summary>
        /// Applies damage, notifies damage listeners, then raises death on a lethal hit.
        /// IsDead is updated before notifications so listeners can detect lethal damage.
        /// </summary>
        /// <param name="damage">
        /// The raw damage to take.
        /// </param>
        /// <param name="onDamageApplied">
        /// Receives actual damage taken before death is raised.
        /// </param>
        public void TakeDamage(int damage, Action<int> onDamageApplied = null)
        {
            if (IsDead)
                return;

            if (damage < 0)
                return;
            
            int previousHealth = CurrentValue;
            CurrentValue = Mathf.Clamp(CurrentValue - damage, 0, MaxValue);
            int actualDamage = Mathf.Max(0, previousHealth - CurrentValue);
            bool died = CurrentValue <= 0;
            IsDead = died;

            OnDamaged?.Invoke(actualDamage);
            onDamageApplied?.Invoke(actualDamage);
            if (died)
                OnDeath?.Invoke();
        }

        /// <summary>
        /// Heals for an amount
        /// </summary>
        /// <param name="amount">
        /// The amount to heal
        /// </param>
        /// <returns>
        /// The actual health restored.
        /// </returns>
        public int Heal(int amount)
        {
            if (IsDead)
                return 0;

            if (amount < 0)
                return 0;
            
            int previousHealth = CurrentValue;
            CurrentValue = Mathf.Clamp(CurrentValue + amount, 0, MaxValue);
            int actualHeal = Mathf.Max(0, CurrentValue - previousHealth);
            OnHeal?.Invoke(amount);
            return actualHeal;
        }

        /// <summary>
        /// Kills by taking remaining current health damage
        /// </summary>
        public void Kill()
        {
            TakeDamage(CurrentValue);
        }
    }
}
