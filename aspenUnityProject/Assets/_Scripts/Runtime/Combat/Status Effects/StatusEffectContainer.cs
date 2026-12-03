using System.Collections.Generic;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    public class StatusEffectContainer<TOwner> where TOwner : IStatusEffectOwner<TOwner>
    {
        private readonly TOwner _owner;
        private List<StatusEffect<TOwner>> _effects = new();
        
        public IReadOnlyList<StatusEffect<TOwner>> Effects => _effects;

        public StatusEffectContainer(TOwner owner)
        {
            _owner = owner;
        }

        public T ApplyStatusEffect<T>(T statusEffect, IStatusEffectSource source) where T : StatusEffect<TOwner>
        {
            T runtimeInstance = statusEffect.GetRuntimeInstance<T>();
            _effects.Add(runtimeInstance);
            runtimeInstance.Init(_owner, source);
            
            return runtimeInstance;
        }

        public void RemoveStatusEffect(StatusEffect<TOwner> statusEffect, bool triggerOnRemoveCallback = true)
        {
            if (!_effects.Remove(statusEffect))
                return;
    
            if (triggerOnRemoveCallback)
                statusEffect.OnRemove();
        }
    }
}