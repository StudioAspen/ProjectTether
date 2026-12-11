using System.Collections.Generic;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.Combat.Threat_Tracker;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Utilities;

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
            if (_combatManager.IsBattleOver || !_combatManager.ActionRunner.IsReadyForNewSequence)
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
            
            _combatManager.ActionRunner.TryStartTurnAction(action);
        }

        private static CombatAction GetNextAction(CombatManager combatManager, Unit aiUnit)
        {
            // Basic attacks affect every unit on a tile, so compare their combined threat.
            Tile bestAttackTile = null;
            float bestAttackThreat = float.NegativeInfinity;
            foreach (Tile tile in combatManager.Tiles.Values)
            {
                if (tile.Units.Count == 0 || tile.CurrentFaction == aiUnit.Data.Faction)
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
            if (aiUnit.CanMove && aiUnit.Suit?.EquippedClassData?.MoveTargetingStrategy != null)
            {
                List<Tile> bestPath = null;
                Tile bestDestination = null;
                float bestPathThreat = float.NegativeInfinity;
                List<Unit> potentialTargets =
                    combatManager.GetAllActiveUnits(unit => unit.Data.Faction != aiUnit.Data.Faction);
                foreach (Unit target in potentialTargets)
                {
                    if (!CombatPathfinder.TryFindPathToAttackRange(aiUnit, target.Tile, out List<Tile> path) || path.Count < 2)
                        continue;

                    Tile destination = null;
                    for (int i = path.Count - 1; i > 0; i--)
                    {
                        if (!MoveAction.CanStart(combatManager, aiUnit, path[i]))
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

                if (bestDestination != null)
                    return new MoveAction(combatManager, aiUnit, bestDestination);
            }
            
            return null;
        }
    }
}
