using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public class DefendAction : CombatAction
    {
        public override bool EndsTurn => true;

        private bool _isCompleted;
        
        public DefendAction(CombatManager combatManager, Unit unit) : base(combatManager, unit)
        {
        }

        public override bool CanStart()
        {
            return !Unit.IsStunned;
        }

        public override void Start()
        {
            
        }

        public override void Resolve()
        {
            Unit.SetDefending(true);
            _combatManager.TurnQueue.SpeedUpNextTurn(Unit, Unit.Suit.EquippedClassData.DefendSpeedMultiplier);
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
