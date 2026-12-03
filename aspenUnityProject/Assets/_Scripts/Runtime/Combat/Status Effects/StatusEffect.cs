namespace _Scripts.Runtime.Combat.Status_Effects
{
    [System.Serializable]
    public abstract class StatusEffect<TOwner> where TOwner : IStatusEffectOwner<TOwner>
    {
        public TOwner Owner { get; private set; }
        public IStatusEffectSource Source { get; private set; }

        public T GetRuntimeInstance<T>() where T : StatusEffect<TOwner>
        {
            return (T)MemberwiseClone();
        }
        
        public void Init(TOwner owner, IStatusEffectSource source)
        {
            Owner = owner;
            Source = source;
            
            OnApply();
        }
        
        private protected abstract void OnApply();
        public abstract void OnRemove();

        private protected void RemoveSelfFromOwner(bool triggerOnRemoveCallback)
        {
            Owner.StatusEffects.RemoveStatusEffect(this, triggerOnRemoveCallback);
        }
    }
}