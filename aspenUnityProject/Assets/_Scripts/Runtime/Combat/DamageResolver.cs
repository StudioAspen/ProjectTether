using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Utilities;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public struct DamageResult
    {
        public int Damage;
        public AttackStatType Type;
        public Element Element;
        public bool IsCritical;
    }

    public static class DamageResolver
    {
        public static bool TryResolve(
            CombatManager combatManager, 
            Unit target, 
            float rawDamage, 
            AttackStatType attackStatType, 
            Element element, 
            IStatusEffectSource source, 
            out DamageResult result)
        {
            result = default;
            
            if (rawDamage < 0)
                return false;

            if (target.Health.IsDead)
                return false;
            
            result = CalculateDamage(combatManager, target, rawDamage, attackStatType, element);
            target.ApplyDamageImmediately(result, source);
            return true;
        }
        
        public static DamageResult CalculateDamage(CombatManager combatManager, Unit target, float damage, AttackStatType attackStatType, Element element)
        {
            GlobalDamageCalculationConstantsSO constants = combatManager.Config.DamageCalculationConstants;
            GlobalAffinityMultipliersSO affinityMultipliers = combatManager.Config.AffinityMultipliers;
            Stat defenseStat = attackStatType.ToDefenseStat();

            float targetDefense = target.Stats[defenseStat].GetFloatValue();
            float defenseMultiplier =
                constants.DefenseHalfDamagePoint / (constants.DefenseHalfDamagePoint + targetDefense);

            float criticalChance = constants.DefaultCriticalChance;
            float criticalMultiplier = 1f;
            bool isCritical = CustomUtils.RollChance(criticalChance);
            if (isCritical)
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

            DamageResult result = new DamageResult()
            {
                Damage = Mathf.RoundToInt(finalDamage),
                Type = attackStatType,
                Element = element,
                IsCritical = isCritical
            };
            return result;
        }
    }
}
