using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.UI;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.CombatStates.Ability
{
    public class UnitCastAbilityState : UnitActionState, ICombatLoggable
    {
        public readonly Tile Tile;
        public readonly Classes.Ability Ability;
        
        public UnitCastAbilityState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit, Tile tile, Classes.Ability ability) : base(stateMachine, context, unit)
        {
            Tile = tile;
            Ability = ability;
        }

        public override void Enter()
        {
            _context.UpdateBattleResult();
        }

        public override bool CanPerform()
        {
            return Classes.Ability.CanCastAbility(Unit, Tile, Ability);
        }

        public string GetLogMessage()
        {
            return $"{Unit.Data.DisplayName} used {Ability.DisplayName} on {Tile.GetDisplayName()}";
        }
    }
}
