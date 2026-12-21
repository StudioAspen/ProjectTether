using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Status_Effects.Unit_Effects;
using _Scripts.Runtime.Combat.Threat_Tracker;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Utilities;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Units
{
    public class Unit : IStatusEffectOwner<Unit>, IStatusEffectSource
    {
        public CombatManager CombatManager { get; }
        public Tile Tile { get; private set; }
        
        public readonly UnitDataSO Data;
        
        private Dictionary<Stat, BuffableFloat> _stats = new();
        public IReadOnlyDictionary<Stat, BuffableFloat> Stats => _stats;
        
        public readonly Health Health;
        public readonly BuffableFloat IncomingDamageMultiplier = new(1f);
        public readonly BuffableFloat DodgeChance = new(0f);

        private readonly int _energyPerStatPoint;
        public int MaxEnergy => Mathf.Max(0, Mathf.RoundToInt(_stats[Stat.Energy].GetFloatValue() * _energyPerStatPoint));
        public int CurrentEnergy { get; private set; }
        
        public StatusEffectContainer<Unit> StatusEffects { get; }
        
        public readonly Suit Suit;
        
        public readonly ThreatTracker ThreatTracker;
        
        /// <summary>
        /// Invoked when the unit is selected for its next turn, after restoring movement permission.
        /// </summary>
        public event Action OnPrepareForTurn = delegate { };

        /// <summary>
        /// Invoked when the unit is forced to skip its action choice.
        /// </summary>
        public event Action OnTurnSkipped = delegate { };

        public bool CanMove { get; private set; }
        public bool IsStunned => StatusEffects.HasEffect<StunEffect>();

        public bool IsDefending => StatusEffects.HasEffect<DefendEffect>();

        public event Action<ExecuteAbilityState> OnAbilityStartedCasting = delegate { };

        /// <summary>
        /// Invoked when damage is attempted to be applied to the unit.
        /// Will still fire when unit is dead
        /// </summary>
        public event Action<ResolvedDamageResult> OnDamageAttempted = delegate { };
        
        public Unit(UnitDataSO data, CombatManager combatManager)
        {
            Data = data;
            CombatManager = combatManager;
            _energyPerStatPoint = combatManager.Config.EnergyPerStatPoint;
            
            // Create runtime buffable stats copy from the data
            foreach (Stat stat in data.BaseStats.Keys)
            {
                int baseValue = data.BaseStats[stat];
                _stats[stat] = new BuffableFloat(baseValue);
            }
            
            StatusEffects = new StatusEffectContainer<Unit>(this);

            if (Data.IsPlayerControlled)
            {
                // All will be injected from GameSession for player controlled units
                Suit = new Suit(combatManager.Config.SuitConstants);
                Suit.UnlockClass(Data.DefaultClassData.Object);
                Suit.EquipClass(Data.DefaultClassData.Object);
                foreach (Ability ability in Data.DefaultClassData.Object.Abilities)
                    Suit.EquipAbility(Data.DefaultClassData.Object, ability);
                foreach (Passive passive in Data.DefaultClassData.Object.Passives)
                    Suit.EquipPassive(Data.DefaultClassData.Object, passive);
            }
            else
            {
                Suit = new Suit(combatManager.Config.SuitConstants);
                Suit.UnlockClass(Data.DefaultClassData.Object);
                Suit.EquipClass(Data.DefaultClassData.Object);
                foreach (Ability ability in Data.DefaultClassData.Object.Abilities)
                    Suit.EquipAbility(Data.DefaultClassData.Object, ability);
                foreach (Passive passive in Data.DefaultClassData.Object.Passives)
                    Suit.EquipPassive(Data.DefaultClassData.Object, passive);
            }
            Suit.ApplyStatsToUnit(this);

            // Initialize resources after the suit has applied its stat modifiers.
            Health = new Health(_stats[Stat.HP], combatManager.Config.HealthPerStatPoint);
            Health.OnDeath += OnDeath;
            RefillEnergyToMax();
            
            ThreatTracker = new ThreatTracker(this, CombatManager.Config.ThreatValues);
        }

        public void Dispose()
        {
            ThreatTracker.Dispose();
            Suit.RemoveFromUnit(this);
            StatusEffects.Dispose();
            
            Health.OnDeath -= OnDeath;
        }

        public void SetTile(Tile tile)
        {
            Tile = tile;
        }

        /// <summary>
        /// Restores movement permission and notifies preparation listeners without running turn-start effects.
        /// </summary>
        public void PrepareForTurn()
        {
            SetMovePermission(true);
            OnPrepareForTurn?.Invoke();
        }

        public void SkipTurn()
        {
            OnTurnSkipped?.Invoke();
        }

        public bool CanMoveToTile(Tile destination)
        {
            if (IsStunned || !CanMove)
                return false;

            if (!Tile.CanTransferUnit(this, destination))
                return false;

            return true;
        }
        
        public void MoveToTile(Tile destination)
        {
            if (!CanMoveToTile(destination))
                return;
            
            Tile.TransferUnit(this, destination);

            SetMovePermission(false);
        }

        public void SetMovePermission(bool isEnabled)
        {
            CanMove = isEnabled;
        }

        public void RefillEnergyToMax()
        {
            CurrentEnergy = MaxEnergy;
        }

        public void RegenerateEnergy(int amount)
        {
            if (amount <= 0)
                return;

            CurrentEnergy += Mathf.Min(amount, MaxEnergy - CurrentEnergy);
        }

        public bool CanUseAbility(Ability sourceAbility, bool requireFullCost = true)
        {
            return Suit.HasAbilityEquipped(sourceAbility) &&
                   (!requireFullCost || CurrentEnergy >= sourceAbility.EnergyCost);
        }

        public bool TryConsumeAbilityCost(Ability sourceAbility, bool requireFullCost = true)
        {
            if (!CanUseAbility(sourceAbility, requireFullCost))
                return false;

            CurrentEnergy = Mathf.Clamp(CurrentEnergy - sourceAbility.EnergyCost, 0, MaxEnergy);
            return true;
        }

        public void PerformBasicAttack(
            Unit target,
            float power,
            AttackStatType type,
            Element element,
            CombatCause cause)
        {
            float attackStatValue = _stats[type.ToAttackStat()].GetFloatValue();
            target.TryTakeDamage(power, attackStatValue, type, element, cause, out _);
        }

        public bool TryTakeDamage(
            float power,
            AttackStatType attackStatType,
            Element element,
            CombatCause cause,
            out ResolvedDamageResult result)
        {
            float attackStatValue = cause.Source is Unit attacker
                ? attacker.Stats[attackStatType.ToAttackStat()].GetFloatValue()
                : 0f;
            return TryTakeDamage(power, attackStatValue, attackStatType, element, cause, out result);
        }

        public bool TryDodge()
        {
            return !Health.IsDead && CustomUtils.RollChance(DodgeChance.GetFloatValue());
        }
        
        /// <summary>
        /// Applies calculated damage, routing negative final amounts through the normal healing flow.
        /// </summary>
        public bool TryTakeDamage(
            float power,
            float attackerAttackStatValue,
            AttackStatType attackStatType, 
            Element element, 
            CombatCause cause,
            out ResolvedDamageResult result)
        {
            CalculatedDamageResult calculatedResult = DamageCalculator.CalculateDamage(
                CombatManager,
                this,
                power,
                attackerAttackStatValue,
                attackStatType,
                element);
            calculatedResult.Damage = Mathf.RoundToInt(calculatedResult.Damage * IncomingDamageMultiplier.GetFloatValue());
            result = new ResolvedDamageResult(this, cause, calculatedResult);

            if (Health.IsDead)
            {
                OnDamageAttempted?.Invoke(result);
                return false;
            }

            if (calculatedResult.Damage < 0)
                return TryHeal(-calculatedResult.Damage, cause);

            if (calculatedResult.Damage == 0)
            {
                OnDamageAttempted?.Invoke(result);
                return true;
            }

            TakeDamage(calculatedResult, cause, out result);
            return true;
        }
        
        public void TakeDamage(CalculatedDamageResult calculatedResult, CombatCause cause, out ResolvedDamageResult resolvedResult)
        {
            ResolvedDamageResult result = new ResolvedDamageResult(this, cause, calculatedResult);
            resolvedResult = result;
            if (calculatedResult.Damage < 0 || Health.IsDead)
                return;

            Health.TakeDamage(calculatedResult.Damage, actualDamage =>
            {
                result.SetAppliedDamage(actualDamage);
                
                OnDamageAttempted?.Invoke(result);
                CombatManager.NotifyUnitDamaged(result);
            });
            resolvedResult = result;
        }
        
        public bool TryHeal(int amount, CombatCause cause)
        {
            if (Health.IsDead || amount < 0 || CombatManager.IsStopped)
                return false;

            Heal(amount, cause);
            return true;
        }
        
        public void Heal(int amount, CombatCause cause)
        {
            if (Health.IsDead || amount < 0)
                return;
            
            int actualHeal = Health.Heal(amount);
            
            CombatManager.NotifyUnitHealed(cause, this, actualHeal);
        }
        
        public Affinity GetElementalAffinity(Element element)
        {
            // The most recently applied matching override wins.
            var effects = StatusEffects.Effects;
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                if (effects[i] is IAffinityOverride modifier && modifier.TryGetAffinityOverride(element, out Affinity affinity))
                    return affinity;
            }

            return Suit.EquippedClassData.ElementalAffinities[element];
        }
        
        private void OnDeath()
        {
            CombatManager.ProcessReactionsState.QueueReaction(new UnitDeathState(CombatManager.StateMachine, CombatManager, this));
        }

        public void NotifyAbilityStartedCasting(ExecuteAbilityState abilityState)
        {
            OnAbilityStartedCasting?.Invoke(abilityState);
        }

        public string GetDisplayName()
        {
            return Data.DisplayName;
        }
    }
}
