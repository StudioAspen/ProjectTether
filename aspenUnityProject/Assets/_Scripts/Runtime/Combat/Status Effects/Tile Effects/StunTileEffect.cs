using System.Collections.Generic;
using _Scripts.Runtime.Combat.Status_Effects.Unit_Effects;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [System.Serializable]
    public class StunTileEffect : OneShotStatusEffect<Tile>
    {
        private protected override void Execute()
        {
            var targets = new List<Unit>(Owner.Units);
            foreach (Unit target in targets)
                target.StatusEffects.ApplyStatusEffect(new StunEffect(), Source);
        }
    }
}
