using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public class RegenerateEnergyEffect : OneShotStatusEffect<Unit>
    {
        [SerializeField, Min(0f), MaxValue(1f)] private float _percent = 0.15f;
        // Ability effects are rebuilt for each resolution. A float copies by value and
        // avoids BuffableFloat's source tracking and deep cloning.
        public float PercentMultiplier { get; private set; } = 1f;

        internal void SetPercentMultiplier(float multiplier)
        {
            PercentMultiplier = multiplier;
        }

        private protected override void Execute()
        {
            float finalPercent = _percent * PercentMultiplier;
            int amount = Mathf.FloorToInt(finalPercent * Owner.Suit.MaxEnergy.GetIntValue());
            Owner.Suit.RegenerateEnergy(amount);
        }
    }
}
