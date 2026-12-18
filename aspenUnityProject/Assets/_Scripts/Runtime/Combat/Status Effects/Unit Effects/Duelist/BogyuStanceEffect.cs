using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class BogyuStanceEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;
        public override bool IsStackable => false;

        private bool _performedCounter;
        
        private protected override void OnApply()
        {
            _performedCounter = false;
            
            Owner.CombatManager.OnTurnStart += OnTurnStart;
            Owner.OnDamageTaken += OnDamageTaken;
        }

        public override void OnRemove()
        {
            Owner.CombatManager.OnTurnStart -= OnTurnStart;
            Owner.OnDamageTaken -= OnDamageTaken;
        }

        private void OnTurnStart(Unit unit)
        {
            _performedCounter = false;
        }

        private void OnDamageTaken(ResolvedDamageResult result)
        {
            if (_performedCounter)
                return;
            
            if (result.Source is not Unit attacker)
                return;

            if (attacker.Health.IsDead)
                return;

            var neighboringCoordinates = CombatHexGrid.GetNeighboringCoordinates(Owner.Tile.CubeCoordinates);
            if (!neighboringCoordinates.Contains(attacker.Tile.CubeCoordinates))
                return;
            
            ExecuteAbilityState abilityState = new ExecuteAbilityState(Owner.CombatManager.StateMachine,
                Owner.CombatManager, Owner, attacker.Tile, Owner.Suit.EquippedClassData.BasicAttackAbility.Object);
            Owner.CombatManager.ProcessReactionsState.QueueReaction(abilityState);
            
            _performedCounter = true;
        }
    }
}