using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Status_Effects.Unit_Effects.Duelist
{
    [System.Serializable]
    public class BogyuHeAssaultPassiveEffect : StatusEffect<Unit>
    {
        public override bool AllowMultiple => false;
        public override bool IsStackable => false;

        [SerializeField] private AssaultStanceEffect _assaultStanceEffect;
        [SerializeField] private BogyuStanceEffect _bogyuStanceEffect;

        private StatusEffect<Unit> _currentStanceEffectInstance;

        private protected override void OnApply()
        {
            Owner.OnAbilityStartedCasting += OnAbilityStartedCasting;
            ChangeStance(_assaultStanceEffect);
        }

        public override void OnRemove()
        {
            Owner.OnAbilityStartedCasting -= OnAbilityStartedCasting;
        }

        private void OnAbilityStartedCasting(ExecuteAbilityState abilityState)
        {
            if (!abilityState.Cause.IsOriginal)
                return;
            
            ChangeStance(Owner.Data.Faction != abilityState.Tile.CurrentFaction ? _assaultStanceEffect : _bogyuStanceEffect);
        }
        
        private void ChangeStance(StatusEffect<Unit> stanceEffect)
        {
            // Check by type since param is a template and not runtime instance
            if (_currentStanceEffectInstance?.GetType() == stanceEffect.GetType())
                return;
            
            if (_currentStanceEffectInstance != null)
            {
                Owner.StatusEffects.RemoveStatusEffect(_currentStanceEffectInstance);
                _currentStanceEffectInstance = null;
            }
            
            _currentStanceEffectInstance = Owner.StatusEffects.ApplyStatusEffect(stanceEffect, Cause);
        }
    }
}