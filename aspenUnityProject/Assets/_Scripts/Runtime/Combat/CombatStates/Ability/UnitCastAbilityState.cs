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
        public readonly AbilitySO Ability;
        
        public UnitCastAbilityState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit, Tile tile, AbilitySO ability) : base(stateMachine, context, unit)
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
            return CanCastAbility(Unit, Tile, Ability);
        }

        public static bool CanCastAbility(Unit unit, Tile tile, AbilitySO ability)
        {
            return CanTargetAbility(unit, tile, ability) && unit.Suit.CanUseAbility(ability);
        }

        public static bool CanTargetAbility(Unit unit, Tile tile, AbilitySO ability)
        {
            if (unit == null || tile == null || ability == null)
                return false;

            if (unit.Health.IsDead || unit.IsStunned)
                return false;

            return ability.TargetingStrategy.IsTileTargetable(unit, tile);
        }

        public string GetLogMessage()
        {
            return $"{Unit.Data.DisplayName} is casting {Ability.DisplayName} on {Tile.GetDisplayName()}";
        }
    }
}
