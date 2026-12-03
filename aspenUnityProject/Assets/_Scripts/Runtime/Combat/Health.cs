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
    }
}