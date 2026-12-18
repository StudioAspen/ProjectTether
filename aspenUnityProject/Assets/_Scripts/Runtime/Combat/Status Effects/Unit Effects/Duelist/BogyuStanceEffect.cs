using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class BogyuStanceEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;
        public override bool IsStackable => false;
        
        private protected override void OnApply()
        {
            Owner.OnDamageTaken += OnDamageTaken;
        }

        public override void OnRemove()
        {
            Owner.OnDamageTaken -= OnDamageTaken;
        }

        private void OnDamageTaken(ResolvedDamageResult result)
        {
            if (result.Source is not Unit attacker)
                return;

            var neighboringCoordinates = CombatHexGrid.GetNeighboringCoordinates(Owner.Tile.CubeCoordinates);
            if (!neighboringCoordinates.Contains(attacker.Tile.CubeCoordinates))
                return;
            
            // execute another attack ability including the cast animation
        }
    }
}