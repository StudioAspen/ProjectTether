using System.Collections.Generic;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tiles;

namespace _Scripts.Runtime.Combat.Units
{
    public class Unit : IStatusEffectOwner<Unit>, IStatusEffectSource
    {
        public readonly Tile Tile;
        
        public UnitDataSO Data { get; private set; }
        
        private Dictionary<Stat, BuffableFloat> _stats = new();
        public IReadOnlyDictionary<Stat, BuffableFloat> Stats => _stats;
        
        public Health Health { get; private set; }
        
        public StatusEffectContainer<Unit> StatusEffects { get; private set; }
        
        public Unit(Tile tile, UnitDataSO data)
        {
            Tile = tile;
            Data = data;
            
            // Create runtime buffable stats copy from the data
            foreach (Stat stat in data.BaseStats.Keys)
            {
                int baseValue = data.BaseStats[stat];
                _stats[stat] = new BuffableFloat(baseValue);
            }
            
            Health = new Health(_stats[Stat.HP]);
            Health.OnDeath += OnDeath;
            
            StatusEffects = new StatusEffectContainer<Unit>(this);
        }

        public void Dispose()
        {
            Health.OnDeath -= OnDeath;
            StatusEffects.Dispose();
        }

        /// <summary>
        /// Called when current health reaches 0
        /// </summary>
        private void OnDeath()
        {
            Tile.CombatManager.RegisterUnitDeath(this);
        }
    }
}
