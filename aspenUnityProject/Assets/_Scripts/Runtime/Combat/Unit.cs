using System.Collections.Generic;
using _Scripts.Runtime.Combat.Status_Effects;

namespace _Scripts.Runtime.Combat
{
    public class Unit : IStatusEffectOwner<Unit>, IStatusEffectSource
    {
        public UnitDataSO Data { get; private set; }
        
        private Dictionary<Stat, BuffableFloat> _stats = new();
        public IReadOnlyDictionary<Stat, BuffableFloat> Stats => _stats;
        
        public Health Health { get; private set; }
        
        public StatusEffectContainer<Unit> StatusEffects { get; private set; }
        

        public Unit(UnitDataSO data)
        {
            Data = data;
            
            // Create runtime buffable stats copy from the data
            foreach (Stat stat in data.BaseStats.Keys)
            {
                int baseValue = data.BaseStats[stat];
                _stats[stat] = new BuffableFloat(baseValue);
            }
            
            Health = new Health(_stats[Stat.HP]);
            
            StatusEffects = new StatusEffectContainer<Unit>(this);
        }
    }
}