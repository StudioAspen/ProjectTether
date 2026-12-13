using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    [System.Serializable]
    public abstract class StatusEffect<TOwner> where TOwner : IStatusEffectOwner<TOwner>
    {
        public TOwner Owner { get; private set; }
        public IStatusEffectSource Source { get; private set; }
        
        [field: FoldoutGroup("Display")]
        [field: SerializeField] public string DisplayName { get; private set; } = "Effect";
        
        public T GetRuntimeInstance<T>() where T : StatusEffect<TOwner>
        {
            return (T)MemberwiseClone();
        }
        
        public void Init(TOwner owner, IStatusEffectSource source)
        {
            Owner = owner;
            Source = source;
            
            OnInit();
            OnApply();
        }

        private protected virtual void OnInit() { }
        
        private protected abstract void OnApply();
        public abstract void OnRemove();

        /// <summary>
        /// Removes and destroys this runtime effect, optionally invoking OnRemove before destruction.
        /// Does nothing if this effect is no longer in the container.
        /// </summary>
        /// <param name="triggerOnRemoveCallback">Whether to invoke OnRemove when the effect is removed.</param>
        private protected void RemoveSelfFromOwner(bool triggerOnRemoveCallback = true)
        {
            Owner.StatusEffects.RemoveStatusEffect(this, triggerOnRemoveCallback);
        }
    }
}
