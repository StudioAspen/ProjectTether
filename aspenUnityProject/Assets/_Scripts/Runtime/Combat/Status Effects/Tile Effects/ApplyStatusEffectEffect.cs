using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [System.Serializable]
    public class ApplyStatusEffectEffect : UnitTargetedTileEffect
    {
        [SerializeReference] private StatusEffect<Unit> _effect;
        
        private protected override void ExecuteOnUnit(Unit target)
        {
            target.StatusEffects.ApplyStatusEffect(_effect, Cause);
        }
    }
}
