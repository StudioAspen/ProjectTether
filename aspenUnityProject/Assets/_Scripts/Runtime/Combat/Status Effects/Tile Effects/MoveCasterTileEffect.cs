using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [System.Serializable]
    public class MoveCasterTileEffect : OneShotStatusEffect<Tile>
    {
        public static bool CanMove(Unit caster, Tile destination)
        {
            return caster.Tile.CanTransferUnit(caster, destination);
        }

        private protected override void Execute()
        {
            if (Cause is not AbilityCause abilityCause)
                return;

            Unit caster = abilityCause.Caster;
            if (caster.Health.IsDead || !CanMove(caster, Owner))
                return;

            caster.Tile.TransferUnit(caster, Owner);
        }
    }
}
