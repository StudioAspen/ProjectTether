namespace _Scripts.Runtime.Combat.Status_Effects
{
    [System.Serializable]
    public abstract class StatusEffect<TOwner> where TOwner : IStatusEffectOwner<TOwner>
    {
        public TOwner Owner { get; private set; }
        public IStatusEffectSource Source { get; private set; }

        /// <summary>
        /// Creates a shallow copy of this effect for runtime use without initializing it or invoking OnApply.
        /// Reference-type fields remain shared with the original effect unless replaced on the copy.
        /// </summary>
        /// <typeparam name="T">A status-effect type compatible with this effect's runtime type.</typeparam>
        /// <returns>A new runtime copy of this effect cast to T.</returns>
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

        /// <summary>
        /// Removes this effect from its owner's status-effect container, optionally invoking OnRemove.
        /// Does nothing if this effect is no longer in the container.
        /// </summary>
        /// <param name="triggerOnRemoveCallback">Whether to invoke OnRemove when the effect is removed.</param>
        private protected void RemoveSelfFromOwner(bool triggerOnRemoveCallback)
        {
            Owner.StatusEffects.RemoveStatusEffect(this, triggerOnRemoveCallback);
        }
    }
}
