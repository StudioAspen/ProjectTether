using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.CombatStates.Ability;
using _Scripts.Runtime.Combat.CombatStates.Basic_Attack;
using _Scripts.Runtime.Combat.CombatStates.Defend;
using _Scripts.Runtime.Combat.CombatStates.Move;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.CombatStates
{
    public class PickActionState : CombatState
    {
        public readonly Unit Unit;

        public PickActionState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit) : base(stateMachine, context)
        {
            Unit = unit;
        }

        public override void Enter()
        {
            _context.UpdateBattleResult();
            if (_context.IsStopped)
                return;

            if (Unit.Health.IsDead)
                Complete();
        }

        private bool CanChooseAction()
        {
            return _context.IsChoosingAction &&
                ReferenceEquals(_stateMachine.CurrentState, this) && !Unit.Health.IsDead;
        }

        public bool TryMove(Tile tile)
        {
            if (!CanChooseAction() || !UnitMoveState.CanMove(Unit, tile))
                return false;
            QueueAction(new UnitMoveState(_stateMachine, _context, Unit, tile),
                new ResolveUnitMoveState(_stateMachine, _context, Unit, tile), true);
            return true;
        }

        public bool TryBasicAttack(Tile tile)
        {
            if (!CanChooseAction() || !UnitBasicAttackState.CanBasicAttack(Unit, tile))
                return false;
            QueueAction(new UnitBasicAttackState(_stateMachine, _context, Unit, tile),
                new ResolveUnitBasicAttackState(_stateMachine, _context, Unit, tile));
            return true;
        }

        public bool TryCastAbility(Tile tile, Classes.Ability ability)
        {
            if (!CanChooseAction() || !UnitCastAbilityState.CanCastAbility(Unit, tile, ability))
                return false;
            QueueAction(new UnitCastAbilityState(_stateMachine, _context, Unit, tile, ability),
                new ResolveUnitCastAbilityState(_stateMachine, _context, Unit, tile, ability));
            return true;
        }

        public bool TryDefend()
        {
            if (!CanChooseAction() || !UnitDefendState.CanDefend(Unit))
                return false;
            QueueAction(new UnitDefendState(_stateMachine, _context, Unit),
                new ResolveUnitDefendState(_stateMachine, _context, Unit));
            return true;
        }

        public void Pass()
        {
            if (CanChooseAction())
                Complete();
        }

        private void QueueAction(CombatState action, CombatState resolution, bool chooseAgain = false)
        {
            StartUnitTurnState startTurn = _context.PeekState() as StartUnitTurnState;
            if (startTurn != null)
                _context.PopState();

            if (chooseAgain)
                _context.PushState(this);
            _context.PushState(resolution);
            _context.PushState(action);
            if (startTurn != null)
                _context.PushState(startTurn);
            Complete();
        }
    }
}
