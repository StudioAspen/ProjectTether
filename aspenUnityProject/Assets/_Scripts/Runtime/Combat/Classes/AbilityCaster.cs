using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Classes
{
    public class AbilityCaster
    {
        public readonly Unit Caster;

        public AbilityCaster(Unit caster)
        {
            Caster = caster;
        }
    }
}