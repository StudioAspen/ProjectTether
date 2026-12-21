using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public class RegenerateEnergyEffect : OneShotStatusEffect<Unit>
    {
        [SerializeField, Min(0f), MaxValue(1f)] private float _percent = 0.15f;
        
        private protected override void Execute()
        {
            int amount = Mathf.FloorToInt(_percent * Owner.Suit.MaxEnergy.GetIntValue());
            Owner.Suit.RegenerateEnergy(amount);
        }
    }
}