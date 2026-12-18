using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Combat_States;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Status_Effects.Unit_Effects;
using _Scripts.Runtime.Combat.Threat_Tracker;
using _Scripts.Runtime.Combat.Tiles;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Units
{
    public class Unit : IStatusEffectOwner<Unit>, IStatusEffectSource
    {
        public readonly CombatManager CombatManager;
        public Tile Tile { get; private set; }
        
        public UnitDataSO Data { get; private set; }
        
        private Dictionary<Stat, BuffableFloat> _stats = new();
        public IReadOnlyDictionary<Stat, BuffableFloat> Stats => _stats;
        
        public Health Health { get; private set; }
        public readonly BuffableFloat IncomingDamageMultiplier = new(1f);
        
        public StatusEffectContainer<Unit> StatusEffects { get; private set; }
        
        public Suit Suit { get; private set; }
        
        
        public readonly ThreatTracker ThreatTracker;
        
        /// <summary>
        /// Invoked when the unit is selected for its next turn, after resetting action availability.
        /// </summary>
        public event Action OnPrepareForTurn = delegate { };

        /// <summary>
        /// Invoked when the unit starts its turn.
        /// </summary>
        public event Action OnTurnStart = delegate { };
        /// <summary>
        /// Invoked when the unit is forced to skip its action choice.
        /// </summary>
        public event Action OnTurnSkipped = delegate { };

        /// <summary>
        /// Invoked when the unit ends its turn.
        /// </summary>
        public event Action OnTurnEnd = delegate { };
        
        public bool CanMove { get; private set; }
        public bool IsStunned => StatusEffects.HasEffect<StunEffect>();
        /// <summary>
        /// Invoked when the unit moves from its previous tile to a new tile.
        /// </summary>
        public event Action<(Tile previousTile, Tile newTile)> OnMove = delegate { };

        public bool IsDefending => StatusEffects.HasEffect<DefendEffect>();

        /// <summary>
        /// Invoked when the unit's basic attack resolves against another unit.
        /// Includes calculated damage, actual health lost, target, and source.
        /// </summary>
        public event Action<ResolvedDamageResult> OnBasicAttack = delegate { };
        
        public event Action<ExecuteAbilityState> OnAbilityStartedCasting = delegate { };

        /// <summary>
        /// Invoked when damage is attempted to be applied to the unit.
        /// Will still fire when unit is dead
        /// </summary>
        public event Action<ResolvedDamageResult> OnDamageAttempted = delegate { };
        
        /// <summary>
        /// Invoked when damage is applied to the unit, before death notifications.
        /// Includes actual health lost, hit metadata, and the damage source.
        /// </summary>
        public event Action<ResolvedDamageResult> OnDamageTaken = delegate { };

        /// <summary>
        /// Invoked when healing is applied, with the actual health restored and its source.
        /// </summary>
        public event Action<(int healAmount, IStatusEffectSource source)> OnHealed = delegate { };
        
        public Unit(UnitDataSO data, CombatManager combatManager)
        {
            Data = data;
            CombatManager = combatManager;
            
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
            }
            else
            {
                Suit = new Suit(combatManager.Config.SuitConstants);
                Suit.UnlockClass(Data.DefaultClassData.Object);
                Suit.EquipClass(Data.DefaultClassData.Object);
                foreach (Ability ability in Data.DefaultClassData.Object.Abilities)
                    Suit.EquipAbility(Data.DefaultClassData.Object, ability);
            }
            Suit.RefillEnergyToMax();
            Suit.ApplyStatsToUnit(this);

            // Initialize health after the suit has applied its max HP modifiers.
            Health = new Health(_stats[Stat.HP]);
            Health.OnDeath += OnDeath;
            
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
        /// Resets action availability when selected, without running turn-start effects.
        /// </summary>
        public void PrepareForTurn()
        {
            SetMovePermission(true);
            OnPrepareForTurn?.Invoke();
        }

        /// <summary>
        /// Starts the turn when the first action or pass is committed.
        /// </summary>
        public void StartTurn()
        {
            OnTurnStart?.Invoke();
        }

        public void EndTurn()
        {
            OnTurnEnd?.Invoke();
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
            Tile previousTile = Tile;
            if (!CanMoveToTile(destination))
                return;
            
            Tile.TransferUnit(this, destination);

            SetMovePermission(false);
            OnMove?.Invoke((previousTile, destination));
        }

        public void SetMovePermission(bool isEnabled)
        {
            CanMove = isEnabled;
        }
        
        public void PerformBasicAttack(Unit target, AttackStatType type, Element element)
        {
            AttackStatType attackStat = type;
            float damage = Stats[attackStat.ToAttackStat()].GetFloatValue();
            
            if (target.TryTakeDamage(damage, this, type, element, out ResolvedDamageResult result))
                OnBasicAttack?.Invoke(result);
        }
        
        public bool TryTakeDamage(
            float rawDamage, 
            IStatusEffectSource source, 
            AttackStatType attackStatType, 
            Element element, 
            out ResolvedDamageResult result)
        {
            CalculatedDamageResult calculatedResult = DamageCalculator.CalculateDamage(CombatManager, this, rawDamage, attackStatType, element);
            calculatedResult.Damage = Mathf.Max(0, Mathf.RoundToInt(calculatedResult.Damage * IncomingDamageMultiplier.GetFloatValue()));
            result = new ResolvedDamageResult()
            {
                CalculatedResult = calculatedResult,
                AppliedDamage = 0,
                Target = this,
                Source = source
            };

            if (Health.IsDead)
            {
                OnDamageAttempted?.Invoke(result);
                return false;
            }

            if (calculatedResult.Damage == 0)
            {
                OnDamageAttempted?.Invoke(result);
                return true;
            }

            if (calculatedResult.Damage < 0)
            {
                TryHeal(-calculatedResult.Damage, source);
                return true;
            }
            
            TakeDamage(calculatedResult, source, out result);
            return true;
        }
        
        public void TakeDamage(CalculatedDamageResult calculatedResult, IStatusEffectSource source, out ResolvedDamageResult resolvedResult)
        {
            ResolvedDamageResult result = new ResolvedDamageResult()
            {
                CalculatedResult = calculatedResult,
                AppliedDamage = 0,
                Target = this,
                Source = source
            };
            resolvedResult = result;
            if (calculatedResult.Damage < 0 || Health.IsDead)
                return;

            Health.TakeDamage(calculatedResult.Damage, actualDamage =>
            {
                result.AppliedDamage = actualDamage;
                
                OnDamageAttempted?.Invoke(result);
                OnDamageTaken?.Invoke(result);
                CombatManager.OnUnitDamaged?.Invoke(result);
            });
            resolvedResult = result;
        }
        
        public bool TryHeal(int amount, IStatusEffectSource source)
        {
            if (Health.IsDead || amount < 0 || CombatManager.IsStopped)
                return false;

            Heal(amount, source);
            return true;
        }
        
        public void Heal(int amount, IStatusEffectSource source)
        {
            if (Health.IsDead || amount < 0)
                return;
            
            int actualHeal = Health.Heal(amount);
            
            OnHealed?.Invoke((actualHeal, source));
            CombatManager.OnUnitHealed?.Invoke((source, this, actualHeal));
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
