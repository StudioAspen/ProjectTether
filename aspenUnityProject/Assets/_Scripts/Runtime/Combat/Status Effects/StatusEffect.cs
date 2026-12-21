using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    public enum StatusEffectKind
    {
        Neutral,
        Buff,
        Debuff
    }

    [System.Serializable]
    public abstract class StatusEffect<TOwner> where TOwner : IStatusEffectOwner<TOwner>
    {
        public TOwner Owner { get; private set; }
        public CombatManager CombatManager { get; private set; }
        public CombatCause Cause { get; private set; }

        [ShowInInspector, ReadOnly, FoldoutGroup("Internal")] public abstract bool AllowMultiple { get; }
        [ShowInInspector, ReadOnly, FoldoutGroup("Internal")] public virtual bool IsStackable => !AllowMultiple;
        public int StackCount { get; protected set; } = 1;
        [ShowInInspector, ReadOnly, FoldoutGroup("Display")] public virtual bool ShowStacks => StackCount > 1;
        [ShowInInspector, ReadOnly, FoldoutGroup("Internal")] public virtual StatusEffectKind Kind => StatusEffectKind.Neutral;
        
        [field: FoldoutGroup("Display")]
        [field: SerializeField] public string DisplayName { get; private protected set; } = "Effect";
        
        public T GetRuntimeInstance<T>() where T : StatusEffect<TOwner>
        {
            T instance = (T)MemberwiseClone();
            instance.StackCount = 1;
            return instance;
        }
        
        public void Init(TOwner owner, CombatCause cause)
        {
            Owner = owner;
            CombatManager = owner.CombatManager;
            Cause = cause;
            
            OnInit();
            OnApply();
        }

        private protected virtual void OnInit() { }

        internal void StackWith(StatusEffect<TOwner> effect, CombatCause cause)
        {
            Cause = cause;
            OnStack(effect, cause);
        }

        /// <summary>
        /// Customizes reapplication to an existing instance. Override without calling
        /// base to refresh or replace settings instead of increasing the stack count.
        /// </summary>
        private protected virtual void OnStack(StatusEffect<TOwner> effect, CombatCause cause)
        {
            StackCount++;
        }
        
        private protected abstract void OnApply();
        public abstract void OnRemove();

        /// <summary>
        /// Removes this runtime effect from its owner's container, optionally invoking OnRemove after removal.
        /// Does nothing if this effect is no longer in the container.
        /// </summary>
        /// <param name="triggerOnRemoveCallback">Whether to invoke OnRemove when the effect is removed.</param>
        private protected void RemoveSelfFromOwner(bool triggerOnRemoveCallback = true)
        {
            Owner.StatusEffects.RemoveStatusEffect(this, triggerOnRemoveCallback);
        }
    }
}
