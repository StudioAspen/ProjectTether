using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Tile_Effects
{
    [CreateAssetMenu(fileName = "New Heal Effect", menuName = "Scriptable Objects/Combat/Status Effects/Tile/Heal Effect")]
    public class HealTileEffectSO : StatusEffectSO<Tile>
    {
        [SerializeField, Min(0f)] private int _healAmount = 5;
        
        private protected override void OnApply(ActionResolution resolution)
        {
            var targets = new List<Unit>(Owner.Units);
            foreach (Unit unit in targets)
                unit.ReceiveHeal(_healAmount, Source, resolution);
            RemoveSelfFromOwner();
        }

        public override void OnRemove()
        {
            
        }
    }
}
