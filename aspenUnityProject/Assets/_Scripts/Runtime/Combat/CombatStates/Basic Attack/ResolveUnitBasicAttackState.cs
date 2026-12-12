using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tiles;
namespace _Scripts.Runtime.Combat.CombatStates.Basic_Attack
{
    public class ResolveUnitBasicAttackState : ResolveCombatState
    {
        public readonly Unit Unit;
        public readonly Tile Tile;

        public ResolveUnitBasicAttackState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit, Tile tile) : base(stateMachine, context)
        {
            Unit = unit;
            Tile = tile;
        }

        private protected override void ApplyEffects()
        {
            if (!UnitBasicAttackState.CanBasicAttack(Unit, Tile))
                return;
            foreach (Unit target in new List<Unit>(Tile.Units))
                Unit.BasicAttack(target);
            Unit.Suit.RegenerateEnergy(Unit.Suit.EquippedClassData.OnBasicAttackEnergyRegen);
        }
    }
}
