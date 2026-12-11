using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public class DefendAction : CombatAction
    {
        public override bool EndsTurn => true;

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

        public override void Complete()
        {
        }
        
        public override string GetLogMessage()
        {
            return $"{Unit.Data.DisplayName} started defending";
        }
    }
}
