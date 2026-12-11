using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Combat_Actions;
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
        
        public Suit Suit { get; private set; }
        
        
        public readonly ThreatTracker ThreatTracker;
        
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
        /// <item><description><c>ActionResolution resolution</c>: Optional context for reactions to this action.</description></item>
        /// </list>
        /// </remarks>
        public event Action<int, IStatusEffectSource, ActionResolution> OnDamageTaken = delegate { };
        /// <summary>
        /// Action invoked when the unit heals.
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item><description><c>int amount</c>: The amount healed.</description></item>
        /// <item><description><c>IStatusEffectSource source</c>: The source of the heal.</description></item>
        /// <item><description><c>ActionResolution resolution</c>: Optional context for reactions to this action.</description></item>
        /// </list>
        /// </remarks>
        public event Action<int, IStatusEffectSource, ActionResolution> OnHeal = delegate { };
        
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
            
            Health = new Health(_stats[Stat.HP]);
            Health.OnDeath += OnDeath;

            StatusEffects = new StatusEffectContainer<Unit>(this);

            if (Data.IsPlayerControlled)
            {
                // All will be injected from GameSession for player controlled units
                Suit = new Suit(combatManager.SuitConstants);
                Suit.UnlockClass(Data.DefaultClassData);
                Suit.EquipClass(Data.DefaultClassData);
                foreach (AbilitySO ability in Data.DefaultClassData.Abilities)
                    Suit.EquipAbility(Data.DefaultClassData, ability);
            }
            else
            {
                Suit = new Suit(combatManager.SuitConstants);
                Suit.UnlockClass(Data.DefaultClassData);
                Suit.EquipClass(Data.DefaultClassData);
                foreach (AbilitySO ability in Data.DefaultClassData.Abilities)
                    Suit.EquipAbility(Data.DefaultClassData, ability);
            }
            Suit.RefillEnergyToMax();
            Suit.ApplyToUnit(this);
            
            ThreatTracker = new ThreatTracker(this, CombatManager.ThreatValues);
        }

        public void Dispose()
        {
            Health.OnDeath -= OnDeath;
            ThreatTracker.Dispose();
            Suit.RemoveFromUnit(this);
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
        
        public void BasicAttack(Unit target, ActionResolution resolution = null)
        {
            int damage = DamageCalculator.CalculateAttackDamage(
                this, 
                target, 
                Suit.EquippedClassData.BasicAttackStatType,
                Suit.EquippedClassData.BasicAttackElement);
            
            target.ReceiveDamage(damage, this, Suit.EquippedClassData.BasicAttackElement, resolution);
            OnBasicAttack?.Invoke(damage, target);
        }

        public void ReceiveDamage(int damage, IStatusEffectSource source, Element element, ActionResolution resolution = null)
        {
            if (damage < 0)
            {
                ReceiveHeal(-damage, source, resolution);
                return;
            }

            int previousHealth = Health.CurrentValue;
            Health.TakeDamage(damage);
            int actualDamage = Mathf.Max(0, previousHealth - Health.CurrentValue);
            
            if (IsDefending)
                Suit.RegenerateEnergy(Suit.EquippedClassData.OnDefendHitEnergyRegen);
            
            OnDamageTaken?.Invoke(actualDamage, source, resolution);
            CombatManager.OnUnitDamaged?.Invoke(source, this, actualDamage);
        }

        public void ReceiveHeal(int amount, IStatusEffectSource source, ActionResolution resolution = null)
        {
            if (amount < 0)
                return;
            
            int previousHealth = Health.CurrentValue;
            Health.Heal(amount);
            int actualHeal = Mathf.Max(0, Health.CurrentValue - previousHealth);
            
            OnHeal?.Invoke(actualHeal, source, resolution);
            CombatManager.OnUnitHealed?.Invoke(source, this, actualHeal);
        }

        public string GetDisplayName()
        {
            return Data.DisplayName;
        }
    }
}
