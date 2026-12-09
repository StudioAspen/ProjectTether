using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public class NoneAction : CombatAction
    {
        public NoneAction(CombatManager combatManager, Unit unit) : base(combatManager, unit)
        {
        }

        public override bool CanStart()
        {
            return true;
        }

        public override void Start()
        {
            _combatManager.CombatActionRunner.ResolvePendingAction(this);
        }

        public override void Resolve()
        {
            
        }

        public override void AddCompletionProgress()
        {
            
        }

        public override bool CanComplete()
        {
            return true;
        }

        public override void Complete()
        {
            
        }
    }
}