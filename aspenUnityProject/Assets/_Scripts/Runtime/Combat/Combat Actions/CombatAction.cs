using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public abstract class CombatAction
    {
        public readonly CombatManager CombatManager;
        public readonly Unit Unit;

        public CombatAction(CombatManager combatManager, Unit unit)
        {
            CombatManager = combatManager;
            Unit = unit;
        }

        public abstract bool CanStart();
        public abstract void Start();
        
        public abstract void Resolve();

        public abstract void AddCompletionProgress();
        public abstract bool CanComplete();
        public abstract void Complete();
    }
}