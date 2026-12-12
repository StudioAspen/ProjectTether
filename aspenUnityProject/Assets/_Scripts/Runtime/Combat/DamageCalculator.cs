using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Utilities;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public static class DamageCalculator
    {
        public static int CalculateDamage(CombatManager combatManager, Unit target, float damage, AttackStatType attackStatType, Element element)
        {
            GlobalDamageCalculationConstantsSO constants = combatManager.DamageCalculationConstants;
            GlobalAffinityMultipliersSO affinityMultipliers = combatManager.AffinityMultipliers;
            Stat defenseStat = attackStatType.ToDefenseStat();

            float targetDefense = target.Stats[defenseStat].GetFloatValue();
            float defenseMultiplier =
                constants.DefenseHalfDamagePoint / (constants.DefenseHalfDamagePoint + targetDefense);

            float criticalChance = constants.DefaultCriticalChance;
            float criticalMultiplier = 1f;
            if (CustomUtils.RollChance(criticalChance))
                criticalMultiplier = constants.CriticalMultiplier;

            float defendMultiplier = target.IsDefending ? constants.DefendMultiplier : 1f;
            
            Affinity targetElementalAffinity = target.Suit.EquippedClassData.ElementalAffinities[element];
            float affinityMultiplier = affinityMultipliers.Multipliers[targetElementalAffinity];

            float randomnessMultiplier = constants.DamageRandomnessMultiplier.GetRandomBetweenComponents();
            
            float finalDamage = 
                damage *
                defenseMultiplier * 
                criticalMultiplier *
                defendMultiplier *
                affinityMultiplier *
                randomnessMultiplier;
            return Mathf.RoundToInt(finalDamage);
        }
    }
}
