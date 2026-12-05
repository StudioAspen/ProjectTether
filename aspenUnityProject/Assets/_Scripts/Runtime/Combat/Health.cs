using System;

namespace _Scripts.Runtime.Combat
{
    public class Health
    {
        public readonly BuffableFloat MaxValue;
        public int CurrentValue { get; private set; }
        
        public bool IsDead { get; private set; }
        
        public event Action OnDeath = delegate { };
        public event Action<int> OnDamaged = delegate { };
        public event Action<int> OnHeal = delegate { };

        public Health(BuffableFloat maxValue)
        {
            MaxValue = maxValue;
            CurrentValue = MaxValue.GetIntValue();
        }

        /// <summary>
        /// Takes damage and handles death if current health drops to 0 or lower
        /// </summary>
        /// <param name="damage">The damage to take</param>
        public void TakeDamage(int damage)
        {
            if (IsDead)
                return;

            if (damage < 0)
                return;
            
            CurrentValue -= damage;
            OnDamaged?.Invoke(damage);
            if (CurrentValue <= 0)
            {
                CurrentValue = 0;
                IsDead = true;
                OnDeath?.Invoke();
            }
        }

        /// <summary>
        /// Heals for an amount
        /// </summary>
        /// <param name="amount">The amount to heal</param>
        public void Heal(int amount)
        {
            if (IsDead)
                return;

            if (amount < 0)
                return;
            
            CurrentValue += amount;
            OnHeal?.Invoke(amount);
            if (CurrentValue >= MaxValue.GetIntValue())
                CurrentValue = MaxValue.GetIntValue();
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