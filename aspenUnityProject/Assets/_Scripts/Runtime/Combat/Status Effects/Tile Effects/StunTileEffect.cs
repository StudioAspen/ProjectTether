using _Scripts.Runtime.Combat.Status_Effects.Unit_Effects;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [System.Serializable]
    public class StunTileEffect : UnitTargetedTileEffect
    {
        [SerializeField] private StunEffect _stunEffect = new();

        private protected override void ExecuteOnUnit(Unit target)
        {
            target.StatusEffects.ApplyStatusEffect(_stunEffect, Cause);
        }
    }
}
