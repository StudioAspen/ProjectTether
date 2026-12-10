using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_Actions;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    public class StatusEffectContainer<TOwner> where TOwner : IStatusEffectOwner<TOwner>
    {
        private readonly TOwner _owner;
        private List<StatusEffectSO<TOwner>> _effects = new();
        
        public IReadOnlyList<StatusEffectSO<TOwner>> Effects => _effects;

        public StatusEffectContainer(TOwner owner)
        {
            _owner = owner;
        }

        /// <summary>
        /// Creates a runtime copy of the supplied effect and adds it to this container.
        /// Initializes the copy with this container's owner and the supplied source, invoking OnApply.
        /// </summary>
        /// <typeparam name="T">The type of status effect to apply.</typeparam>
        /// <param name="statusEffect">The effect to copy for this application.</param>
        /// <param name="source">The source responsible for applying the effect.</param>
        /// <param name="resolution">Optional action context for work started during application.</param>
        /// <returns>The initialized runtime copy of the supplied effect.</returns>
        public T ApplyStatusEffect<T>(T statusEffect, IStatusEffectSource source, ActionResolution resolution = null) where T : StatusEffectSO<TOwner>
        {
            T runtimeInstance = statusEffect.GetRuntimeInstance<T>();
            _effects.Add(runtimeInstance);
            runtimeInstance.Init(_owner, source, resolution);
            
            return runtimeInstance;
        }

        /// <summary>
        /// Removes the supplied runtime effect, optionally invoking OnRemove before destroying the clone.
        /// Does nothing if the effect is not in this container.
        /// </summary>
        /// <param name="statusEffect">The runtime effect instance to remove.</param>
        /// <param name="triggerOnRemoveCallback">Whether to invoke OnRemove after removal. Defaults to true.</param>
        public void RemoveStatusEffect(StatusEffectSO<TOwner> statusEffect, bool triggerOnRemoveCallback = true)
        {
            if (!_effects.Remove(statusEffect))
                return;
    
            // Try-block to ensure that if the status effect throws exception when removed, it's still destroyed
            try
            {
                if (triggerOnRemoveCallback)
                    statusEffect.OnRemove();
            }
            finally
            {
                UnityEngine.Object.Destroy(statusEffect);
            }
        }

        /// <summary>
        /// Destroys all remaining runtime clones without invoking OnRemove during owner teardown.
        /// </summary>
        public void Dispose()
        {
            foreach (StatusEffectSO<TOwner> effect in _effects)
                UnityEngine.Object.Destroy(effect);

            _effects.Clear();
        }
    }
}
