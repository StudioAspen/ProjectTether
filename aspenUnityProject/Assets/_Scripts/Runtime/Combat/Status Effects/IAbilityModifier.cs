using _Scripts.Runtime.Combat.Classes;

namespace _Scripts.Runtime.Combat.Status_Effects
{
    public interface IAbilityModifier
    {
        /// <summary>
        /// Configures a fresh runtime ability for targeting or execution.
        /// This can be called repeatedly for previews and should only modify the supplied ability.
        /// </summary>
        void ModifyAbility(ResolvedAbility ability);
    }
}
