using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public abstract class ElementAffinityOverrideEffect : TurnDurationStatusEffect, IAffinityOverride
    {
        [SerializeField] private Element _element;
        [SerializeField] private Affinity _affinity;

        public bool TryGetAffinityOverride(Element element, out Affinity affinity)
        {
            affinity = _affinity;
            return element == _element;
        }
    }
}
