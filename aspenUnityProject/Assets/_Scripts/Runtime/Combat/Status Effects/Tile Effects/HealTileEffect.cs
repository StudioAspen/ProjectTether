using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_States.Damage;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [System.Serializable]
    public class HealTileEffect : OneShotStatusEffect<Tile>
    {
        [SerializeField, Min(0f)] private int _healAmount = 5;

        private protected override void Execute()
        {
            var targets = new List<Unit>(Owner.Units);
            foreach (Unit target in targets)
                target.QueueHealing(_healAmount, Source);
        }
    }
}
