using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public class MoveAction : CombatAction
    {
        public override bool EndsTurn => false;

        public readonly Tile Tile;

        private bool _isCompleted;

        public MoveAction(CombatManager combatManager, Unit unit, Tile tile) : base(combatManager, unit)
        {
            Tile = tile;
        }

        public override bool CanStart()
        {
            if (!Unit.CanMoveToTile(Tile))
                return false;

            return true;
        }

        public override void Start()
        {
            Unit.MoveToTile(Tile);
        }

        public override void Resolve()
        {
   
        }

        public override void AddCompletionProgress()
        {
            _isCompleted = true;
        }

        public override bool CanComplete()
        {
            return _isCompleted;
        }

        public override void Complete()
        {
            
        }
    }
}
