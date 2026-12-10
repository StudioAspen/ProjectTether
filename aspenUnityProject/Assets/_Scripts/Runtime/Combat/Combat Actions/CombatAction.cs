using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public abstract class CombatAction
    {
        private protected readonly CombatManager _combatManager;
        public readonly Unit Unit;

        public abstract bool EndsTurn { get; }

        public CombatAction(CombatManager combatManager, Unit unit)
        {
            _combatManager = combatManager;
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
