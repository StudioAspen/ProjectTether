using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Combat.Tiles;
namespace _Scripts.Runtime.Combat.Combat_States.Move
{
    public class ResolveUnitMoveState : ResolveCombatState
    {
        public readonly Unit Unit;
        public readonly Tile Tile;

        public ResolveUnitMoveState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit, Tile tile) : base(stateMachine, context)
        {
            Unit = unit;
            Tile = tile;
        }

        private protected override void ApplyEffects()
        {
            if (!UnitMoveState.CanMove(Unit, Tile))
                return;
            Unit.MoveToTile(Tile);
        }
    }
}
