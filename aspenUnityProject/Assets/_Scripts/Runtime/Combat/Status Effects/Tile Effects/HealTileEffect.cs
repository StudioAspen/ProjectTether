using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [System.Serializable]
    public class HealTileEffect : UnitTargetedTileEffect
    {
        [SerializeField, Min(0f)] private int _healAmount = 5;

        private protected override void ExecuteOnUnit(Unit target)
        {
            target.TryHeal(_healAmount, Cause);
        }
    }
}
