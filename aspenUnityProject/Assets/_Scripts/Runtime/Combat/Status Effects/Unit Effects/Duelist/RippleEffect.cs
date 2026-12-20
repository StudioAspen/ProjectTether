using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class RippleEffect : StatBuffEffect, IBasicAttackElementOverride
    {
        [SerializeField] private Element _basicAttackElement;
        
        public Element GetElementOverride()
        {
            return _basicAttackElement;
        }
    }
}
