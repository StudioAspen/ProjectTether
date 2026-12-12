using System.Collections.Generic;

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
        /// <returns>The initialized runtime copy of the supplied effect.</returns>
        public T ApplyStatusEffect<T>(T statusEffect, IStatusEffectSource source) where T : StatusEffectSO<TOwner>
        {
            T runtimeInstance = statusEffect.GetRuntimeInstance<T>();
            _effects.Add(runtimeInstance);
            runtimeInstance.Init(_owner, source);
            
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
    
            if (triggerOnRemoveCallback)
                statusEffect.OnRemove();
            DestroyEffect(statusEffect);
        }

        /// <summary>
        /// Destroys all remaining runtime clones without invoking OnRemove during owner teardown.
        /// </summary>
        public void Dispose()
        {
            foreach (StatusEffectSO<TOwner> effect in _effects)
                DestroyEffect(effect);

            _effects.Clear();
        }

        private static void DestroyEffect(StatusEffectSO<TOwner> effect)
        {
            if (UnityEngine.Application.isPlaying)
                UnityEngine.Object.Destroy(effect);
            else
                UnityEngine.Object.DestroyImmediate(effect);
        }
    }
}
