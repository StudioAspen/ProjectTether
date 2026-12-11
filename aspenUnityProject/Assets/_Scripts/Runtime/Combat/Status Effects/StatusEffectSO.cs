using _Scripts.Runtime.Combat.Combat_Actions;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    public abstract class StatusEffectSO<TOwner> : ScriptableObject where TOwner : IStatusEffectOwner<TOwner>
    {
        public TOwner Owner { get; private set; }
        public IStatusEffectSource Source { get; private set; }
        
        [field: Header("Display")]
        [field: SerializeField] public string DisplayName { get; private set; } = "New Status Effect";

        /// <summary>
        /// Clones this effect for runtime use through Unity's serialization without initializing it or invoking OnApply.
        /// Serialized data is copied according to Unity's serialization rules; referenced Unity objects remain shared.
        /// The caller owns the runtime clone and must destroy it when it is no longer needed.
        /// </summary>
        /// <typeparam name="T">A status-effect type compatible with this effect's runtime type.</typeparam>
        /// <returns>A new runtime copy of this effect cast to T.</returns>
        public T GetRuntimeInstance<T>() where T : StatusEffectSO<TOwner>
        {
            return (T)ScriptableObject.Instantiate(this);
        }
        
        public void Init(TOwner owner, IStatusEffectSource source, ActionReactionGroup reactions = null)
        {
            Owner = owner;
            Source = source;
            
            OnInit();
            OnApply(reactions);
        }

        private protected virtual void OnInit() { }
        
        // The context belongs to this application, not to later persistent-effect ticks.
        private protected abstract void OnApply(ActionReactionGroup reactions);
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
