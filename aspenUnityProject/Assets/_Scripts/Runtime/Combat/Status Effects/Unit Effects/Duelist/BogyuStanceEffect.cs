using System.Collections.Generic;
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

        public BogyuStanceEffect()
        {
            DisplayName = "Bōgyu Stance";
        }

        private protected override void OnApply()
        {
            _performedCounter = false;

            CombatManager.OnTurnStart += OnTurnStart;
            CombatManager.OnUnitDamaged += OnUnitDamaged;
        }

        public override void OnRemove()
        {
            CombatManager.OnTurnStart -= OnTurnStart;
            CombatManager.OnUnitDamaged -= OnUnitDamaged;
        }

        private void OnTurnStart(Unit unit)
        {
            _performedCounter = false;
        }

        private void OnUnitDamaged(ResolvedDamageResult result)
        {
            if (!ReferenceEquals(result.Target, Owner))
                return;

            if (_performedCounter)
                return;

            if (result.Source is not Unit attacker)
                return;

            if (attacker.Health.IsDead)
                return;

            var neighboringCoordinates = CombatHexGrid.GetNeighboringCoordinates(Owner.Tile.CubeCoordinates);
            if (!neighboringCoordinates.Contains(attacker.Tile.CubeCoordinates))
                return;

            AbilityCause cause = new AbilityCause(
                Owner,
                attacker.Tile,
                Owner.Suit.EquippedClassData.BasicAttackAbility.Object,
                false); // Not an original attack

            ExecuteAbilityState abilityState = new ExecuteAbilityState(CombatManager.StateMachine, CombatManager, cause);
            CombatManager.ProcessReactionsState.QueueReaction(abilityState);

            _performedCounter = true;
        }

        public override Dictionary<string, object> GetTooltipValues()
        {
            Dictionary<string, object> values = base.GetTooltipValues();
            values["counterattacksRemaining"] = _performedCounter ? 0 : 1;
            return values;
        }
    }
}
