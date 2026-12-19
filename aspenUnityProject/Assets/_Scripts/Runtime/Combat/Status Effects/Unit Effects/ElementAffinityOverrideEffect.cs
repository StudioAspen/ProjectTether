using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public abstract class ElementAffinityOverrideEffect : StatusEffect<Unit>, IAffinityOverride
    {
        [SerializeField] private Element _element;
        [SerializeField] private Affinity _affinity;

        public bool TryGetAffinityOverride(Element element, out Affinity affinity)
        {
            affinity = _affinity;
            return element == _element;
        }

        private protected override void OnApply() { }
        public override void OnRemove() { }
    }
}