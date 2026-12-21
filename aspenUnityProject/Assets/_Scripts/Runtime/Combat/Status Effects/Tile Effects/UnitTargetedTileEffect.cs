using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [Serializable]
    public abstract class UnitTargetedTileEffect : OneShotStatusEffect<Tile>
    {
        private HashSet<Unit> _dodgedUnits = new();

        internal void SetDodgedUnits(IReadOnlyCollection<Unit> dodgedUnits)
        {
            _dodgedUnits = dodgedUnits.ToHashSet();
        }

        private protected sealed override void Execute()
        {
            IReadOnlyCollection<Unit> dodgedUnits = _dodgedUnits;
            _dodgedUnits = null;

            var targets = new List<Unit>(Owner.Units);
            foreach (Unit target in targets)
            {
                if (!dodgedUnits.Contains(target))
                    ExecuteOnUnit(target);
            }
        }

        private protected abstract void ExecuteOnUnit(Unit target);
    }
}
