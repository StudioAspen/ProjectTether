using System.Collections.Generic;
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

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            values["element"] = _element;
            values["affinity"] = _affinity;
            return values;
        }
    }
}
