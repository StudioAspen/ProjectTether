using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Utilities;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class EnemyBehaviorState : State<CombatManagerBehavior>
    {
        private bool _isDeciding;
        
        public EnemyBehaviorState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        public override void Enter()
        {
            _isDeciding = true;
        }

        public override void Exit()
        {
            _isDeciding = false;
        }

        public override void Update()
        {
            CombatManager combatManager = _context.CombatManager;
            if (combatManager == null)
                return;

            if (combatManager.IsBattleOver || combatManager.CombatActionRunner.IsPendingAction)
                return;

            if (!_isDeciding)
                return;

            Unit enemy = combatManager.CurrentTurnUnit;
            if (enemy == null)
                return;

            if (enemy.Health.IsDead || enemy.Tile == null || enemy.Data.Faction != Faction.Enemy)
                return;

            _isDeciding = false;
            if (enemy.IsStunned)
            {
                combatManager.StartNextTurn();
                return;
            }

            var action = GetNextAction(combatManager, enemy);
            if (action == null)
            {
                combatManager.StartNextTurn();
                return;
            }
            
            combatManager.CombatActionRunner.StartAction(action);
        }

        private CombatAction GetNextAction(CombatManager combatManager, Unit enemy)
        {
            // Basic attacks affect every unit on a tile, so compare their combined threat.
            BasicAttackAction bestAttack = null;
            float bestAttackThreat = float.NegativeInfinity;
            foreach (Vector3Int coordinate in CubeTileCoordinates.GetNeighboringCoordinates(enemy.Tile.CubeCoordinates))
            {
                if (!combatManager.Tiles.TryGetValue(coordinate, out Tile tile))
                    continue;

                if (tile.Units.Count == 0)
                    continue;
                
                if(tile.CurrentFaction != Faction.Ally)
                    continue;

                BasicAttackAction attack = new BasicAttackAction(combatManager, enemy, tile);
                if (!attack.CanStart())
                    continue;

                float threat = GetTileThreat(combatManager, enemy, tile);
                if (bestAttack == null || threat > bestAttackThreat)
                {
                    bestAttack = attack;
                    bestAttackThreat = threat;
                }
            }

            if (bestAttack != null)
            {
                if (CustomUtils.RollChance(0.25f))
                {
                    DefendAction defend = new DefendAction(combatManager, enemy);
                    if (defend.CanStart())
                        return defend;
                }

                return bestAttack;
            }
            
            // Approach the ally with the shortest reachable path to attack range.
            // Prefer higher combined tile threat when paths are equally short.
            // Recalculate each turn because units and tile acceptance can change.
            if (enemy.CanMove)
            {
                List<Tile> bestPath = null;
                float bestPathThreat = float.NegativeInfinity;
                foreach (Unit target in combatManager.GetAllActiveUnits())
                {
                    if (target.Health.IsDead || target.Tile == null || target.Data.Faction != Faction.Ally)
                        continue;

                    if (!CombatPathfinder.TryFindPathToAttackRange(enemy, target.Tile, out List<Tile> path) || path.Count < 2)
                        continue;

                    float threat = GetTileThreat(combatManager, enemy, target.Tile);
                    if (bestPath == null || path.Count < bestPath.Count ||
                        (path.Count == bestPath.Count && threat > bestPathThreat))
                    {
                        bestPath = path;
                        bestPathThreat = threat;
                    }
                }

                // Index zero is the current tile. Only take the next step this turn.
                if (bestPath != null)
                {
                    MoveAction moveAction = new MoveAction(combatManager, enemy, bestPath[1]);
                    if (moveAction.CanStart())
                        return moveAction;
                }
            }
            
            return null;
        }

        private float GetTileThreat(CombatManager combatManager, Unit enemy, Tile tile)
        {
            float threat = 0f;
            foreach (Unit target in tile.Units)
                threat += combatManager.ThreatTracker.GetThreat(enemy, target);

            return threat;
        }
    }
}
