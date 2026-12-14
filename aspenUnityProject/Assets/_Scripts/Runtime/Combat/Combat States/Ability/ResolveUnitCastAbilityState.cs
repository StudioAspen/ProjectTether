using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Tiles;
namespace _Scripts.Runtime.Combat.CombatStates.Ability
{
    public class ResolveUnitCastAbilityState : ResolveCombatState
    {
        public readonly Unit Unit;
        public readonly Tile Tile;
        public readonly Classes.Ability Ability;

        public ResolveUnitCastAbilityState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit, Tile tile, Classes.Ability ability) : base(stateMachine, context)
        {
            Unit = unit;
            Tile = tile;
            Ability = ability;
        }

        private protected override void ApplyEffects()
        {
            Classes.Ability.TryResolve(Unit, Tile, Ability);
        }
    }
}
