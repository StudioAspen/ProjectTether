using _Scripts.Runtime.Combat.Status_Effects.Unit_Effects;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [System.Serializable]
    public class StunTileEffect : UnitTargetedTileEffect
    {
        private protected override void ExecuteOnUnit(Unit target)
        {
            target.StatusEffects.ApplyStatusEffect(new StunEffect(), Cause);
        }
    }
}
