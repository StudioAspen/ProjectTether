using System.Collections.Generic;
using System.Linq;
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
            ResolvedAbility basicAttack = ResolvedAbility.Resolve(aiUnit, aiUnit.Suit.EquippedClassData.BasicAttackAbility.Object);
            PickActionState actions = (PickActionState)combatManager.StateMachine.CurrentState;

            if (basicAttack == null)
            {
                actions.Pass();
                return;
            }

            Tile attackTile = FindBestAttackTile(combatManager, basicAttack);
            if (attackTile != null)
            {
                if (CustomUtils.RollChance(0.25f) && actions.TryDefend())
                    return;

                actions.TryBasicAttack(attackTile);
                return;
            }

            Tile moveDestination = FindBestMoveDestination(combatManager, basicAttack);
            if (moveDestination != null && actions.TryMove(moveDestination))
                return;

            actions.Pass();
        }

        private static Tile FindBestAttackTile(CombatManager combatManager, ResolvedAbility basicAttack)
        {
            Unit aiUnit = basicAttack.Caster;
            // Include the resolved area when the ability applies effects to those tiles.
            Tile bestAttackTile = null;
            float bestAttackThreat = float.NegativeInfinity;
            bool hasAreaEffects = basicAttack.HasAreaEffects;
            foreach (Tile tile in combatManager.Tiles.Values)
            {
                if (!Ability.CanCast(basicAttack, tile))
                    continue;

                IEnumerable<Tile> affectedTiles = hasAreaEffects ? basicAttack.GetAreaTiles(tile).Prepend(tile) : new[] { tile };
                List<Tile> opposingTiles = affectedTiles.Where(target => target.Units.Count > 0 && target.CurrentFaction != aiUnit.Data.Faction).ToList();
                if (opposingTiles.Count == 0)
                    continue;

                float threat = opposingTiles.Sum(target => ThreatTracker.GetThreatFromTile(target, aiUnit));
                if (bestAttackTile == null || threat > bestAttackThreat)
                {
                    bestAttackTile = tile;
                    bestAttackThreat = threat;
                }
            }

            return bestAttackTile;
        }

        private static Tile FindBestMoveDestination(CombatManager combatManager, ResolvedAbility basicAttack)
        {
            Unit aiUnit = basicAttack.Caster;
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
                if (!CombatPathfinder.TryFindPathToAbilityRange(basicAttack, target.Tile, out List<Tile> path) || path.Count < 2)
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
