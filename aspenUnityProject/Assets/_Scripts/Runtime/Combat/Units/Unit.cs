using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tiles;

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
        public event Action<Tile> OnMove = delegate { };
        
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

        public void NotifyTurnStarted()
        {
            OnTurnStart?.Invoke();
        }

        public void NotifyTurnEnded()
        {
            OnTurnEnd?.Invoke();
        }

        public void NotifyMove(Tile tile)
        {
            OnMove?.Invoke(tile);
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
    }
}
