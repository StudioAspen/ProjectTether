using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Status_Effects.Tile_Effects;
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
        /// The resolved configuration for this cast, created when execution begins.
        /// </summary>
        public ResolvedAbility ResolvedAbility { get; private set; }
        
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
        
        private readonly HashSet<Unit> _dodgedUnits = new();
        private bool IsGuaranteedHit => !Cause.IsOriginal || !ResolvedAbility.UseAccuracy;
        
        public ExecuteAbilityState(
            StateMachine<CombatManager> stateMachine, 
            CombatManager context, 
            AbilityCause cause) : base(stateMachine, context, cause.Caster)
        {
            Cause = cause;
        }

        public override void Enter()
        {
            ResolvedAbility = ResolvedAbility.Resolve(Unit, Cause.SourceAbility);
            if (!Ability.CanCast(ResolvedAbility, Tile, Cause.IsOriginal))
            {
                Outcome = CastOutcome.Cancelled;
                Complete();
                return;
            }
            
            AreaTiles = ResolvedAbility.GetAreaTiles(Tile);
            Unit.NotifyAbilityStartedCasting(this);

            if (IsGuaranteedHit)
                Outcome = CastOutcome.Hit;
            else if (CustomUtils.RollChance(ResolvedAbility.Accuracy))
                Outcome = CastOutcome.Hit;
            else
                Outcome = CastOutcome.Miss;
        }

        public override bool CanPerform()
        {
            return Outcome != CastOutcome.Cancelled && Ability.CanCast(ResolvedAbility, Tile, false);
        }
        
        public void CompleteCastPresentation()
        {
            if (HasCompletedCastPresentation)
                return;

            HasCompletedCastPresentation = true;
            
            if (Outcome == CastOutcome.Hit && !Ability.TryConsumeEnergy(ResolvedAbility, Tile, Cause.IsOriginal))
                Outcome = CastOutcome.Cancelled;

            if (Outcome == CastOutcome.Hit)
                ResolveTargetDodges();
            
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
            
            if (!ResolvedAbility.UsesImpacts)
                return;

            int expectedIndex = _resolvedImpactIndex + 1;
            if (index != expectedIndex)
            {
                Debug.LogError($"Expected impact {expectedIndex}, received {index}");
                return;
            }
            
            if (!ResolvedAbility.ImpactEffects.TryGet(index, out AbilityEffectsGroup effectsGroup))
                return;
            
            _resolvedImpactIndex = index;
            effectsGroup?.ApplyEffectsGroup(Unit, Tile, AreaTiles, Cause, _dodgedUnits);
        }

        private void ResolveRemainingImpacts()
        {
            if (!CanResolveEffects)
                return;
            
            if (!ResolvedAbility.UsesImpacts)
                return;
            
            for (int i = _resolvedImpactIndex + 1; i < ResolvedAbility.ImpactEffects.Count; i++)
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
            ResolvedAbility.CompleteEffects?.ApplyEffectsGroup(Unit, Tile, AreaTiles, Cause, _dodgedUnits);

            CompleteAbilityState();
        }

        private void QueueTargetDodges()
        {
            IEnumerable<Tile> targetTiles = ResolvedAbility.HasAreaEffects ? AreaTiles.Prepend(Tile) : new[] { Tile };
            foreach (Unit target in targetTiles.SelectMany(tile => tile.Units).Distinct())
                _context.ProcessReactionsState.QueueReaction(new UnitDodgeState(_stateMachine, _context, target));
        }

        private void ResolveTargetDodges()
        {
            if (IsGuaranteedHit)
                return;

            var dodgeableGroups = ResolvedAbility.EffectGroups.Where(group => group.ConsiderDodge).ToList();
            IEnumerable<Tile> targetTiles = dodgeableGroups.Any(group => group.AreaTileEffects.OfType<UnitTargetedTileEffect>().Any())
                ? AreaTiles
                : Array.Empty<Tile>();
            if (dodgeableGroups.Any(group => group.CenterTileEffects.OfType<UnitTargetedTileEffect>().Any()))
                targetTiles = targetTiles.Prepend(Tile);

            foreach (Unit target in targetTiles.SelectMany(tile => tile.Units).Distinct())
            {
                if (ReferenceEquals(target, Unit) || !target.TryDodge())
                    continue;

                _dodgedUnits.Add(target);
                _context.ProcessReactionsState.QueueReaction(new UnitDodgeState(_stateMachine, _context, target));
            }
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
            return $"{Unit.Data.DisplayName} used {Cause.SourceAbility?.DisplayName} on {Tile.GetDisplayName()}";
        }
    }
}
