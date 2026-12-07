using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    public class BasicAttackAction : CombatAction
    {
        public readonly Tile Tile;

        public BasicAttackAction(CombatManager combatManager, Unit unit, Tile tile) : base(combatManager, unit)
        {
            Tile = tile;
        }

        public override bool TryBegin()
        {
            if (!Tile.CanBeAttackedByFaction(Unit.Data.Faction))
                return false;

            return true;
        }

        public override void Complete()
        {
            List<Unit> targetUnits = new(Tile.Units); // Make a copy because units may be removed from death
            foreach (Unit targetUnit in targetUnits)
                Unit.BasicAttack(targetUnit);
            
            CombatManager.EndCurrentTurn();
        }
    }
}