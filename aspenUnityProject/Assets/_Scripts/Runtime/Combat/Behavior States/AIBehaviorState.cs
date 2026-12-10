using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Threat_Tracker;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Utilities;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class AIBehaviorState : State<CombatManagerBehavior>
    {
        private CombatManager _combatManager;
        private Unit _currentUnit => _combatManager.CurrentTurnUnit;
        
        private bool _isDeciding;
        
        public AIBehaviorState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
            _combatManager = context.CombatManager;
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
            if (_combatManager.IsBattleOver || !_combatManager.CombatActionRunner.IsReady)
                return;

            if (!_isDeciding)
                return;
            
            if (_currentUnit == null)
                return;

            _isDeciding = false;
            if (_currentUnit.IsStunned)
            {
                _combatManager.StartNextTurn();
                return;
            }

            CombatAction action = GetNextAction(_combatManager, _currentUnit);
            if (action == null)
            {
                _combatManager.StartNextTurn();
                return;
            }
            
            _combatManager.CombatActionRunner.StartAction(action);
        }

        private static CombatAction GetNextAction(CombatManager combatManager, Unit aiUnit)
        {
            // Basic attacks affect every unit on a tile, so compare their combined threat.
            Tile bestAttackTile = null;
            float bestAttackThreat = float.NegativeInfinity;
            foreach (Vector3Int coordinate in CubeTileCoordinates.GetNeighboringCoordinates(
                         aiUnit.Tile.CubeCoordinates, aiUnit.CurrentClassData.AttackRange))
            {
                if (!combatManager.Tiles.TryGetValue(coordinate, out Tile tile))
                    continue;

                if (tile.Units.Count == 0)
                    continue;

                if (!BasicAttackAction.CanStart(combatManager, aiUnit, tile))
                    continue;

                float threat = ThreatTracker.GetThreatFromTile(tile, aiUnit);
                if (bestAttackTile == null || threat > bestAttackThreat)
                {
                    bestAttackTile = tile;
                    bestAttackThreat = threat;
                }
            }

            if (bestAttackTile != null)
            {
                if (CustomUtils.RollChance(0.25f))
                {
                    DefendAction defend = new DefendAction(combatManager, aiUnit);
                    if (defend.CanStart())
                        return defend;
                }

                return new BasicAttackAction(combatManager, aiUnit, bestAttackTile);
            }
            
            // Approach the ally with the shortest reachable path to attack range.
            // Prefer higher combined tile threat when paths are equally short.
            // Recalculate each turn because units and tile acceptance can change.
            if (aiUnit.CanMove && aiUnit.CurrentClassData.MoveRange > 0)
            {
                List<Tile> bestPath = null;
                float bestPathThreat = float.NegativeInfinity;
                List<Unit> potentialTargets =
                    combatManager.GetAllActiveUnits(unit => unit.Data.Faction != aiUnit.Data.Faction);
                foreach (Unit target in potentialTargets)
                {
                    if (!CombatPathfinder.TryFindPathToAttackRange(aiUnit, target.Tile, out List<Tile> path) || path.Count < 2)
                        continue;

                    float threat = ThreatTracker.GetThreatFromTile(target.Tile, aiUnit);
                    if (bestPath == null || path.Count < bestPath.Count ||
                        (path.Count == bestPath.Count && threat > bestPathThreat))
                    {
                        bestPath = path;
                        bestPathThreat = threat;
                    }
                }

                // Index zero is the current tile. Stop at attack range or the movement limit.
                if (bestPath != null)
                {
                    int destinationIndex = Mathf.Min(aiUnit.CurrentClassData.MoveRange, bestPath.Count - 1);
                    Tile destination = bestPath[destinationIndex];
                    if (MoveAction.CanStart(combatManager, aiUnit, destination))
                        return new MoveAction(combatManager, aiUnit, destination);
                }
            }
            
            return null;
        }
    }
}
