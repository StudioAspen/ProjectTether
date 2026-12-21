using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public abstract class StatBuffEffect : TurnDurationStatusEffect, IHasBuffType
    {
        public abstract BuffType BuffType { get; }

        [SerializeField] private Stat _stat;
        [SerializeField] private int _flatIncrease = 0;
        [SerializeField] private float _multiplier = 1f;
        
        private protected override void ApplyEffect()
        {
            Owner.Stats[_stat].AddFlatAmount(_flatIncrease, this);
            Owner.Stats[_stat].AddMultiplier(_multiplier, this);
        }

        private protected override void RemoveEffect()
        {
            Owner.Stats[_stat].ClearBuffsFromSource(this);
        }
    }
}
