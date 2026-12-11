using _Scripts.Runtime.Combat.UI;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public abstract class CombatAction
    {
        private protected readonly CombatManager _combatManager;
        public readonly Unit Unit;

        public ActionResolution Resolution { get; } = new();

        public abstract bool EndsTurn { get; }

        public CombatAction(CombatManager combatManager, Unit unit)
        {
            _combatManager = combatManager;
            Unit = unit;
        }

        public abstract bool CanStart();
        public abstract void Start();
        
        public abstract void Resolve();

        public abstract void Complete();

        public virtual string GetLogMessage()
        {
            return $"{Unit.Data.DisplayName} performed a {GetType().Name}";
        }
    }
}
