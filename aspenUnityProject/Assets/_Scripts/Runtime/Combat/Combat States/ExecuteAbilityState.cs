using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.UI;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.Utilities;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Combat_States
{
    public class ExecuteAbilityState : UnitActionState, ICombatLoggable
    {
        public readonly AbilityCause Cause;
        public Tile Tile => Cause.TargetTile;
        public IReadOnlyList<Tile> AreaTiles { get; private set; } = Array.Empty<Tile>();
        
        /// <summary>
        /// The mutable ability instance for this cast. Cause.Ability identifies the source ability.
        /// </summary>
        public Ability Ability { get; }
        
        public bool HasCompletedCastPresentation { get; private set; }

        public enum CastOutcome
        {
            Hit,
            Miss,
            Cancelled
        }
        public CastOutcome Outcome { get; private set; }
        public event Action OnCastCompleted = delegate { };

        private bool CanResolveEffects => HasCompletedCastPresentation && Outcome == CastOutcome.Hit;
        private int _resolvedImpactIndex = -1;
        
        public ExecuteAbilityState(
            StateMachine<CombatManager> stateMachine, 
            CombatManager context, 
            AbilityCause cause) : base(stateMachine, context, cause.Caster)
        {
            Cause = cause;
            Ability = cause.Ability?.CreateCastInstance();
        }

        public override void Enter()
        {
            if (!Ability.CanCastAbility(Unit, Tile, Ability, Cause.IsOriginal))
            {
                Outcome = CastOutcome.Cancelled;
                Complete();
                return;
            }
            
            Unit.NotifyAbilityStartedCasting(this);
            AreaTiles = Ability.GetAreaTiles(Unit, Tile);

            if (!Cause.IsOriginal) // Non-original abilities are guaranteed to hit
                Outcome = CastOutcome.Hit;
            else if (CustomUtils.RollChance(Ability.Accuracy))
                Outcome = CastOutcome.Hit;
            else
                Outcome = CastOutcome.Miss;
        }

        public override bool CanPerform()
        {
            return Ability.CanCastAbility(Unit, Tile, Ability, false);
        }
        
        public void CompleteCastPresentation()
        {
            if (HasCompletedCastPresentation)
                return;

            HasCompletedCastPresentation = true;
            
            if (Outcome == CastOutcome.Hit && !Ability.TryConsumeEnergy(Unit, Tile, Ability, Cause.IsOriginal))
                Outcome = CastOutcome.Cancelled;
            
            OnCastCompleted?.Invoke();

            if (Outcome == CastOutcome.Miss)
            {
                QueueTargetDodges();
                CompleteAbilityState();
            }
            else if (Outcome == CastOutcome.Cancelled)
                CompleteAbilityState();
        }

        public void ResolveImpact(int index)
        {
            if (!CanResolveEffects)
                return;
            
            if (!Ability.UsesImpacts)
                return;

            int expectedIndex = _resolvedImpactIndex + 1;
            if (index != expectedIndex)
            {
                Debug.LogError($"Expected impact {expectedIndex}, received {index}");
                return;
            }
            
            if (!Ability.ImpactEffects.TryGet(index, out AbilityEffectsGroup effectsGroup))
                return;
            
            _resolvedImpactIndex = index;
            effectsGroup?.ApplyEffectsGroup(Unit, Tile, AreaTiles, Cause);
        }

        private void ResolveRemainingImpacts()
        {
            if (!CanResolveEffects)
                return;
            
            if (!Ability.UsesImpacts)
                return;
            
            for (int i = _resolvedImpactIndex + 1; i < Ability.ImpactEffects.Count; i++)
                ResolveImpact(i);
        }

        /// <summary>
        /// Resolves any remaining impacts, completion effects,
        /// and triggers reaction processing right after completing the state.
        /// </summary>
        public void CompleteAbilityPresentation()
        {
            if (!CanResolveEffects)
                return;
            
            ResolveRemainingImpacts();
            Ability.CompleteEffects?.ApplyEffectsGroup(Unit, Tile, AreaTiles, Cause);

            CompleteAbilityState();
        }

        private void QueueTargetDodges()
        {
            bool hasAreaEffects = Ability.EffectGroups.Any(group => group?.AreaTileEffects.Any(effect => effect != null) == true);
            IEnumerable<Tile> targetTiles = hasAreaEffects ? AreaTiles.Prepend(Tile) : new[] { Tile };
            foreach (Unit target in targetTiles.SelectMany(tile => tile.Units).Distinct())
                _context.ProcessReactionsState.QueueReaction(new UnitDodgeState(_stateMachine, _context, target));
        }
        
        private void CompleteAbilityState()
        {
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
