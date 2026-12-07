using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public class MoveAction : CombatAction
    {
        public readonly Tile Tile;

        public MoveAction(CombatManager combatManager, Unit unit, Tile tile) : base(combatManager, unit)
        {
            Tile = tile;
        }

        public override bool TryBegin()
        {
            if (!Unit.TryMoveTo(Tile))
            {
                Debug.LogWarning($"Failed to move unit {Unit.Data.DisplayName} to tile at {Tile.CubeCoordinates}");
                return false;
            }

            return true;
        }

        public override void Complete()
        {
            
        }
    }
}