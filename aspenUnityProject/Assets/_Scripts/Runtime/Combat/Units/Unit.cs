using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Utilities;
using UnityEngine;
using Random = UnityEngine.Random;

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
            
            StatusEffects = new StatusEffectContainer<Unit>(this);
        }

        public void Dispose()
        {
            Health.OnDeath -= OnDeath;
            StatusEffects.Dispose();
        }

        public void SetTile(Tile tile)
        {
            Tile = tile;
        }

        public void StartTurn()
        {
            CanMove = true;
            
            OnTurnStart?.Invoke();
        }

        public void EndTurn()
        {
            OnTurnEnd?.Invoke();
        }

        public bool CanMoveToTile(Tile destination)
        {
            if (!CanMove)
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

            CanMove = false;
            OnMove?.Invoke(previousTile, destination);
        }

        public void SetMovePermission(bool isEnabled)
        {
            CanMove = isEnabled;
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
            int damage = CalculateAttackDamage(target, CurrentClassData.BasicAttackStatType, CurrentClassData.BasicAttackElement);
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
            
            Health.TakeDamage(damage);
            OnDamageTaken?.Invoke(damage, source);
        }

        public void ReceiveHeal(int amount, IStatusEffectSource source)
        {
            if (amount < 0)
                return;
            
            Health.Heal(amount);
            OnHeal?.Invoke(amount, source);
        }

        private int CalculateAttackDamage(Unit target, AttackStatType attackStatType, Element element)
        {
            GlobalDamageCalculationConstantsSO constants = CombatManager.DamageCalculationConstants;
            
            Stat attackStat = attackStatType.ToAttackStat();
            Stat defenseStat = attackStatType.ToDefenseStat();

            float userAttack = _stats[attackStat].GetFloatValue();

            float targetDefense = target.Stats[defenseStat].GetFloatValue();
            float defenseMultiplier =
                constants.DefenseHalfDamagePoint / (constants.DefenseHalfDamagePoint + targetDefense);

            float criticalChance = constants.DefaultCriticalChance;
            float criticalMultiplier = 1f;
            if (CustomUtils.RollChance(criticalChance))
                criticalMultiplier = constants.CriticalMultiplier;
            
            Affinity targetElementalAffinity = target.CurrentClassData.ElementalAffinities[element];
            float affinityMultiplier = CombatManager.AffinityMultipliers.Multipliers[targetElementalAffinity];

            float randomnessMultiplier = constants.DamageRandomnessMultiplier.GetRandomBetweenComponents();
            
            float finalDamage = 
                userAttack * 
                defenseMultiplier * 
                criticalMultiplier *
                affinityMultiplier *
                randomnessMultiplier;
            return Mathf.RoundToInt(finalDamage);
        }
    }
}
