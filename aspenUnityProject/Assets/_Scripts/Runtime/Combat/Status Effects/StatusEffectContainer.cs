using System.Collections.Generic;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    public class StatusEffectContainer
    {
        private readonly IStatusEffectOwner _owner;
        private List<StatusEffect> _effects = new();
        
        public IReadOnlyList<StatusEffect> Effects => _effects;

        public StatusEffectContainer(IStatusEffectOwner owner)
        {
            _owner = owner;
        }

        public T ApplyStatusEffect<T>(T statusEffect, IStatusEffectSource source) where T : StatusEffect
        {
            T runtimeInstance = statusEffect.GetRuntimeInstance<T>();
            runtimeInstance.Init(_owner, source);
            _effects.Add(runtimeInstance);
            
            return runtimeInstance;
        }

        public void RemoveStatusEffect(StatusEffect statusEffect)
        {
            if (!_effects.Contains(statusEffect))
                return;
            
            statusEffect.OnRemove();
            _effects.Remove(statusEffect);
        }
    }
}