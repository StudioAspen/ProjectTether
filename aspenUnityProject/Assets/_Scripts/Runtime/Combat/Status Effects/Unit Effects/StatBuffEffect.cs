using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public abstract class StatBuffEffect : StatusEffect<Unit>
    {
        [SerializeField] private Stat _stat;
        [SerializeField] private int _flatIncrease = 0;
        [SerializeField] private float _multiplier = 1f;

        private protected override void OnApply()
        {
            Owner.Stats[_stat].AddFlatAmount(_flatIncrease, this);
            Owner.Stats[_stat].AddMultiplier(_multiplier, this);
        }

        public override void OnRemove()
        {
            Owner.Stats[_stat].ClearBuffsFromSource(this);
        }
    }
}