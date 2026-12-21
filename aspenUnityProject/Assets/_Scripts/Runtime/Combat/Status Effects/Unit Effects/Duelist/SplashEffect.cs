using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Tile_Targeting_Strategies;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class SplashEffect : StatusEffect<Unit>, IAbilityModifier, IHasBuffType
    {
        public BuffType BuffType => BuffType.Buff;
        public override bool AllowMultiple => false;
        public override bool IsStackable => false;

        [SerializeReference] private TileTargetingStrategy _areaTargetingStrategy = new RangeTargetingStrategy(
            TileTargetingStrategy.UnitTargetType.Any, 1);

        public SplashEffect()
        {
            DisplayName = "Splash";
        }

        private protected override void OnApply()
        {
            Owner.OnAbilityStartedCasting += OnAbilityStartedCasting;
        }

        public override void OnRemove()
        {
            Owner.OnAbilityStartedCasting -= OnAbilityStartedCasting;
        }

        public void ModifyAbility(ResolvedAbility ability)
        {
            if (!IsBasicAttack(ability.Source))
                return;

            ability.SetAimTargetingStrategy(new RangeTargetingStrategy(TileTargetingStrategy.UnitTargetType.Any, 0));
            ability.SetAreaTargetingStrategy(_areaTargetingStrategy);

            foreach (AbilityEffectsGroup group in ability.EffectGroups)
                group.MoveCenterTileEffectsToArea();
        }

        private void OnAbilityStartedCasting(ExecuteAbilityState state)
        {
            if (IsBasicAttack(state.Cause.SourceAbility))
                RemoveSelfFromOwner();
        }

        private bool IsBasicAttack(Ability ability)
        {
            AbilityReference basicAttack = Owner.Suit.EquippedClassData?.BasicAttackAbility;
            return basicAttack?.HasValue == true && ReferenceEquals(ability, basicAttack.Object);
        }
    }
}
