using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Status_Effects;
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
        
        public StatusEffectContainer<Unit> StatusEffects { get; private set; }
        
        public ClassData CurrentClassData { get; private set; }
        
        public event Action OnTurnStart = delegate { };
        public event Action OnTurnEnd = delegate { };
        
        public bool CanMove { get; private set; }
        public bool IsStunned { get; private set; }
        /// <summary>
        /// Action invoked when the unit is moved from one tile to another.
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item><description><c>Tile previousTile</c>: The tile that the unit occupied previously.</description></item>
        /// <item><description><c>Tile newTile</c>: The new tile that the unit occupies.</description></item>
        /// </list>
        /// </remarks>
        public event Action<Tile, Tile> OnMove = delegate { };

        public bool IsDefending { get; private set; }
        /// <summary>
        /// Action invoked when the unit basic attacks another unit.
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item><description><c>int damage</c>: The basic attack damage.</description></item>
        /// <item><description><c>Unit target</c>: The unit targeted by the basic attack.</description></item>
        /// </list>
        /// </remarks>
        public event Action<int, Unit> OnBasicAttack = delegate { };
        /// <summary>
        /// Action invoked when the unit takes damage from another unit.
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item><description><c>int damage</c>: The amount of damage taken.</description></item>
        /// <item><description><c>IStatusEffectSource source</c>: The source of the damage.</description></item>
        /// </list>
        /// </remarks>
        public event Action<int, IStatusEffectSource> OnDamageTaken = delegate { };
        /// <summary>
        /// Action invoked when the unit heals.
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item><description><c>int amount</c>: The amount healed.</description></item>
        /// <item><description><c>IStatusEffectSource source</c>: The source of the heal.</description></item>
        /// </list>
        /// </remarks>
        public event Action<int, IStatusEffectSource> OnHeal = delegate { };
        
        public ThreatTracker ThreatTracker { get; private set; }
        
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

            ApplyClass(Data.DefaultClassData);
            
            Health = new Health(_stats[Stat.HP]);
            Health.OnDeath += OnDeath;

            ThreatTracker = new ThreatTracker(this, CombatManager.ThreatValues);
            StatusEffects = new StatusEffectContainer<Unit>(this);
        }

        public void Dispose()
        {
            Health.OnDeath -= OnDeath;
            ThreatTracker.Dispose();
            StatusEffects.Dispose();
        }

        public void SetTile(Tile tile)
        {
            Tile = tile;
        }

        public void StartTurn()
        {
            SetStunned(false);
            SetMovePermission(true);
            SetDefending(false);
            
            OnTurnStart?.Invoke();
        }

        public void EndTurn()
        {
            OnTurnEnd?.Invoke();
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
            OnMove?.Invoke(previousTile, destination);
        }

        public void SetMovePermission(bool isEnabled)
        {
            CanMove = isEnabled;
        }

        public void SetStunned(bool isStunned)
        {
            IsStunned = isStunned;
        }

        public void SetDefending(bool isDefending)
        {
            IsDefending = isDefending;
        }
        
        /// <summary>
        /// Called when current health reaches 0
        /// </summary>
        private void OnDeath()
        {
            CombatManager.RegisterUnitDeath(this);
        }

        public void ApplyClass(ClassData classData)
        {
            if (ReferenceEquals(classData, CurrentClassData))
                return;
            
            RemoveCurrentClass();
            
            CurrentClassData = classData;
            
            // Apply all bonus stats
            foreach (Stat stat in classData.BonusStats.Keys)
            {
                int bonus = classData.BonusStats[stat];
                _stats[stat].AddFlatAmount(bonus, classData);
            }
            
            // Apply stat proficiency at the end
            foreach (Stat stat in classData.StatProficiencies.Keys)
            {
                Tier tier = classData.StatProficiencies[stat];
                float multiplier = CombatManager.TierMultipliers.Multipliers[tier];
                _stats[stat].AddMultiplier(multiplier, classData, 1);
            }
        }

        private void RemoveCurrentClass()
        {
            if (CurrentClassData == null)
                return;

            // Remove all class buffs
            foreach (Stat stat in _stats.Keys)
                _stats[stat].ClearBuffsFromSource(CurrentClassData);
            
            CurrentClassData = null;
        }
        
        public void BasicAttack(Unit target)
        {
            int damage = DamageCalculator.CalculateAttackDamage(
                this, 
                target, 
                CurrentClassData.BasicAttackStatType, 
                CurrentClassData.BasicAttackElement);
            
            target.ReceiveDamage(damage, this, CurrentClassData.BasicAttackElement);
            OnBasicAttack?.Invoke(damage, target);
        }

        public void ReceiveDamage(int damage, IStatusEffectSource source, Element element)
        {
            if (damage < 0)
            {
                ReceiveHeal(-damage, source);
                return;
            }

            int previousHealth = Health.CurrentValue;
            Health.TakeDamage(damage);
            int actualDamage = Mathf.Max(0, previousHealth - Health.CurrentValue);
            
            OnDamageTaken?.Invoke(actualDamage, source);
            CombatManager.OnUnitDamaged?.Invoke(source, this, actualDamage);
        }

        public void ReceiveHeal(int amount, IStatusEffectSource source)
        {
            if (amount < 0)
                return;
            
            int previousHealth = Health.CurrentValue;
            Health.Heal(amount);
            int actualHeal = Mathf.Max(0, Health.CurrentValue - previousHealth);
            
            OnHeal?.Invoke(actualHeal, source);
            CombatManager.OnUnitHealed?.Invoke(source, this, actualHeal);
        }
    }
}
