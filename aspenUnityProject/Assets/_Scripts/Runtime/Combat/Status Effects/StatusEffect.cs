namespace _Scripts.Runtime.Combat.Status_Effects
{
    [System.Serializable]
    public abstract class StatusEffect
    {
        public IStatusEffectOwner Owner { get; private set; }
        public IStatusEffectSource Source { get; private set; }

        public T GetRuntimeInstance<T>() where T : StatusEffect
        {
            return MemberwiseClone() as T;
        }
        
        public void Init(IStatusEffectOwner owner, IStatusEffectSource source)
        {
            Owner = owner;
            Source = source;
            
            OnApply();
        }

        private protected virtual void OnApply()
        {
            
        }

        public virtual void OnRemove()
        {
            
        }

        private protected void RemoveSelfFromOwner()
        {
            Owner.StatusEffects.RemoveStatusEffect(this);
        }
    }
}