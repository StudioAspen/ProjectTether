using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects
{
    [System.Serializable]
    public class RegenerateEnergyEffect : OneShotStatusEffect<Unit>
    {
        [SerializeField, Min(0f)] private int _amount = 1;
        
        private protected override void Execute()
        {
            Owner.Suit.RegenerateEnergy(_amount);
        }
    }
}