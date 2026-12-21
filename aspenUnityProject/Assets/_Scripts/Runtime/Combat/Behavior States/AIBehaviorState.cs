using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Threat_Tracker;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Utilities;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class AIBehaviorState : CombatManagerBehaviorState
    {
        private readonly CombatManager _combatManager;
        private bool _isDeciding;

        public AIBehaviorState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
            _combatManager = context.CombatManager;
        }

        public override void Enter()
        {
            _isDeciding = true;
            base.Enter();
        }

        public override void Exit()
        {
            _isDeciding = false;
            base.Exit();
        }

        public override void Update()
        {
            if (!_isDeciding || !_combatManager.IsChoosingAction)
                return;
            _isDeciding = false;
            Unit unit = _combatManager.CurrentTurnUnit;
            if (unit.IsStunned)
            {
                ((PickActionState)_combatManager.StateMachine.CurrentState).Pass();
                return;
            }
            PickAction(_combatManager, unit);
        }

        private static void PickAction(CombatManager combatManager, Unit aiUnit)
        {
            Ability basicAttack = aiUnit.Suit.EquippedClassData.BasicAttackAbility.Object;
            PickActionState actions = (PickActionState)combatManager.StateMachine.CurrentState;

            Tile attackTile = FindBestAttackTile(combatManager, aiUnit, basicAttack);
            if (attackTile != null)
            {
                if (CustomUtils.RollChance(0.25f) && actions.TryDefend())
                    return;

                actions.TryBasicAttack(attackTile);
                return;
            }

            Tile moveDestination = FindBestMoveDestination(combatManager, aiUnit, basicAttack);
            if (moveDestination != null && actions.TryMove(moveDestination))
                return;

            actions.Pass();
        }

        private static Tile FindBestAttackTile(CombatManager combatManager, Unit aiUnit, Ability basicAttack)
        {
            // Basic attacks affect every unit on a tile, so compare their combined threat.
            Tile bestAttackTile = null;
            float bestAttackThreat = float.NegativeInfinity;
            foreach (Tile tile in combatManager.Tiles.Values)
            {
                if (tile.Units.Count == 0 || tile.CurrentFaction == aiUnit.Data.Faction)
                    continue;

                if (!basicAttack.AimTargetingStrategy.IsTileTargetable(aiUnit, tile))
                    continue;

                float threat = ThreatTracker.GetThreatFromTile(tile, aiUnit);
                if (bestAttackTile == null || threat > bestAttackThreat)
                {
                    bestAttackTile = tile;
                    bestAttackThreat = threat;
                }
            }

            return bestAttackTile;
        }

        private static Tile FindBestMoveDestination(CombatManager combatManager, Unit aiUnit, Ability basicAttack)
        {
            if (!aiUnit.CanMove || aiUnit.Suit?.EquippedClassData?.MoveTargetingStrategy == null)
                return null;

            // Approach the target with the shortest reachable path to attack range.
            // Prefer higher combined tile threat when paths are equally short.
            // Recalculate each turn because units and tile acceptance can change.
            List<Tile> bestPath = null;
            Tile bestDestination = null;
            float bestPathThreat = float.NegativeInfinity;
            List<Unit> potentialTargets =
                combatManager.GetAllActiveUnits(unit => unit.Data.Faction != aiUnit.Data.Faction);
            foreach (Unit target in potentialTargets)
            {
                if (!CombatPathfinder.TryFindPathToAbilityRange(aiUnit, target.Tile, basicAttack, out List<Tile> path) || path.Count < 2)
                    continue;

                Tile destination = null;
                for (int i = path.Count - 1; i > 0; i--)
                {
                    if (!UnitMoveState.CanMove(aiUnit, path[i]))
                        continue;

                    destination = path[i];
                    break;
                }

                if (destination == null)
                    continue;

                float threat = ThreatTracker.GetThreatFromTile(target.Tile, aiUnit);
                if (bestPath == null || path.Count < bestPath.Count ||
                    (path.Count == bestPath.Count && threat > bestPathThreat))
                {
                    bestPath = path;
                    bestDestination = destination;
                    bestPathThreat = threat;
                }
            }

            return bestDestination;
        }
    }
}
