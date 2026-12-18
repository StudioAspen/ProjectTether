using System;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.UI;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Utilities;

namespace _Scripts.Runtime.Combat.Combat_States
{
    public class ExecuteAbilityState : UnitActionState, ICombatLoggable
    {
        public readonly Tile Tile;
        public readonly Ability Ability;

        public bool HasCompletedCastPresentation { get; private set; }
        
        public event Action OnCastCompleted = delegate { };
        
        public ExecuteAbilityState(StateMachine<CombatManager> stateMachine, CombatManager context, Unit unit, Tile tile, Ability ability) : base(stateMachine, context, unit)
        {
            Tile = tile;
            Ability = ability;
        }

        public override void Enter()
        {
            if (!Ability.TryConsumeEnergy(Unit, Tile, Ability))
            {
                Complete();
                return;
            }
            
            Unit.NotifyAbilityStartedCasting(this);
        }

        public override bool CanPerform()
        {
            return Ability.CanCastAbility(Unit, Tile, Ability);
        }
        
        public void CompleteCastPresentation()
        {
            if (HasCompletedCastPresentation)
                return;

            HasCompletedCastPresentation = true;
            OnCastCompleted?.Invoke();
        }
        
        public void ResolveImpact(int index)
        {
            if (!HasCompletedCastPresentation)
                return;
            
            if (!Ability.UsesImpacts)
                return;

            if (!Ability.ImpactEffects.TryGet(index, out Ability.EffectsGroup effectsGroup))
                return;
            
            effectsGroup.ApplyEffectsGroup(Unit, Tile, new AbilityCause(Unit, Ability));
        }

        public void ResolveAllImpacts()
        {
            if (!HasCompletedCastPresentation)
                return;
            
            if (!Ability.UsesImpacts)
                return;
            
            foreach (var impactEffects in Ability.ImpactEffects)
                impactEffects.ApplyEffectsGroup(Unit, Tile, new AbilityCause(Unit, Ability));
        }

        public void CompleteAbilityPresentation()
        {
            if (!HasCompletedCastPresentation)
                return;
            
            Ability.CompleteEffects.ApplyEffectsGroup(Unit, Tile, new AbilityCause(Unit, Ability));
            
            _context.PushState(_context.ProcessReactionsState);
            Complete();
        }

        public override void Exit()
        {
            OnCastCompleted = null;
        }
        
        public string GetLogMessage()
        {
            return $"{Unit.Data.DisplayName} used {Ability.DisplayName} on {Tile.GetDisplayName()}";
        }
    }
}
