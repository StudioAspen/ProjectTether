using UnityEngine;

namespace _Scripts.Runtime.Combat.Statuses.StatusEffects
{
    [System.Serializable]
    public abstract class StatusEffect
    {
        public abstract void Execute(StatusContext sc);
    }
}