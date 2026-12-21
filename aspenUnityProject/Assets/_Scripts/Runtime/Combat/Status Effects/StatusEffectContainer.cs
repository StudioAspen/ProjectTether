using System;
using System.Collections.Generic;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    public class StatusEffectContainer<TOwner> where TOwner : IStatusEffectOwner<TOwner>
    {
        private readonly TOwner _owner;
        private List<StatusEffect<TOwner>> _effects = new();
        
        public IReadOnlyList<StatusEffect<TOwner>> Effects => _effects;

        public bool HasEffect<T>() where T : StatusEffect<TOwner>
        {
            return GetEffect<T>() != null;
        }

        /// <summary>
        /// Returns the first active runtime effect of the requested type, or null if absent.
        /// </summary>
        public T GetEffect<T>() where T : StatusEffect<TOwner>
        {
            return _effects.Find(effect => effect is T) as T;
        }

        public StatusEffectContainer(TOwner owner)
        {
            _owner = owner;
        }

        /// <summary>
        /// Creates a runtime copy, or invokes OnStack on an existing effect of the same
        /// concrete type when multiple instances are disallowed. Rejects duplicates
        /// when both AllowMultiple and IsStackable are false.
        /// </summary>
        /// <typeparam name="T">The type of status effect to apply.</typeparam>
        /// <param name="statusEffect">The effect to copy for this application.</param>
        /// <param name="cause">The combat cause associated with this application or reapplication.</param>
        /// <returns>The new or stacked runtime instance, or null for a rejected duplicate.</returns>
        public T ApplyStatusEffect<T>(T statusEffect, CombatCause cause) where T : StatusEffect<TOwner>
        {
            if (statusEffect == null)
                throw new ArgumentNullException(nameof(statusEffect));

            if (!statusEffect.AllowMultiple)
            {
                foreach (StatusEffect<TOwner> effect in _effects)
                {
                    if (effect.GetType() != statusEffect.GetType())
                        continue;

                    if (!effect.IsStackable)
                        return null;

                    effect.StackWith(statusEffect, cause);
                    return (T)effect;
                }
            }

            T runtimeInstance = statusEffect.GetRuntimeInstance<T>();
            _effects.Add(runtimeInstance);
            runtimeInstance.Init(_owner, cause);
            
            return runtimeInstance;
        }

        /// <summary>
        /// Removes the supplied runtime effect from this container, optionally invoking OnRemove after removal.
        /// Does nothing if the effect is not in this container.
        /// </summary>
        /// <param name="statusEffect">The runtime effect instance to remove.</param>
        /// <param name="triggerOnRemoveCallback">Whether to invoke OnRemove after removal. Defaults to true.</param>
        public void RemoveStatusEffect(StatusEffect<TOwner> statusEffect, bool triggerOnRemoveCallback = true)
        {
            if (!_effects.Remove(statusEffect))
                return;
    
            if (triggerOnRemoveCallback)
                statusEffect.OnRemove();
        }

        /// <summary>
        /// Removes remaining runtime effects and releases their subscriptions during owner teardown.
        /// </summary>
        public void Dispose()
        {
            foreach (StatusEffect<TOwner> effect in new List<StatusEffect<TOwner>>(_effects))
                RemoveStatusEffect(effect);
        }
    }
}
