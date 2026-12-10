using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Utilities;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public static class DamageCalculator
    {
        public static int CalculateAttackDamage(Unit attacker, Unit target, AttackStatType attackStatType, Element element)
        {
            GlobalDamageCalculationConstantsSO constants = attacker.CombatManager.DamageCalculationConstants;
            GlobalAffinityMultipliersSO affinityMultipliers = attacker.CombatManager.AffinityMultipliers;
            
            Stat attackStat = attackStatType.ToAttackStat();
            Stat defenseStat = attackStatType.ToDefenseStat();

            float userAttack = attacker.Stats[attackStat].GetFloatValue();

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
                userAttack * 
                defenseMultiplier * 
                criticalMultiplier *
                defendMultiplier *
                affinityMultiplier *
                randomnessMultiplier;
            return Mathf.RoundToInt(finalDamage);
        }
    }
}
