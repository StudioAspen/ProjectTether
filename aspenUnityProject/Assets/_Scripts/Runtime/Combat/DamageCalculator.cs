using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Units;
using _Scripts.Runtime.Utilities;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public struct CalculatedDamageResult
    {
        public int Damage;
        public AttackStatType Type;
        public Element Element;
        public bool IsCritical;
    }

    public sealed class ResolvedDamageResult
    {
        public readonly CalculatedDamageResult CalculatedResult;
        public int AppliedDamage { get; private set; }

        public readonly Unit Target;
        public readonly CombatCause Cause;

        public IStatusEffectSource Source => Cause.Source;

        public ResolvedDamageResult(
            Unit target,
            CombatCause cause,
            CalculatedDamageResult calculatedResult)
        {
            Target = target;
            Cause = cause;
            CalculatedResult = calculatedResult;
        }

        public void SetAppliedDamage(int damage)
        {
            AppliedDamage = damage;
        }
    }

    public static class DamageCalculator
    {
        public static CalculatedDamageResult CalculateDamage(
            CombatManager combatManager,
            Unit target,
            float power,
            float attackStatValue,
            AttackStatType attackStatType,
            Element element)
        {
            GlobalDamageCalculationConstantsSO constants = combatManager.Config.DamageCalculationConstants;
            GlobalAffinityMultipliersSO affinityMultipliers = combatManager.Config.AffinityMultipliers;
            Stat defenseStat = attackStatType.ToDefenseStat();

            float attackMultiplier = 1f + attackStatValue / constants.AttackDoubleDamagePoint;

            float targetDefense = target.Stats[defenseStat].GetFloatValue();
            float defenseMultiplier = constants.DefenseHalfDamagePoint / (constants.DefenseHalfDamagePoint + targetDefense);
            
            bool isCritical = CustomUtils.RollChance(constants.DefaultCriticalChance);
            float criticalMultiplier = isCritical ? constants.CriticalMultiplier : 1f;

            float defendMultiplier = target.IsDefending ? constants.DefendMultiplier : 1f;
            
            Affinity targetElementalAffinity = target.GetElementalAffinity(element);
            float affinityMultiplier = affinityMultipliers.Multipliers[targetElementalAffinity];

            float randomnessMultiplier = constants.DamageRandomnessMultiplier.GetRandomBetweenComponents();
            
            float finalDamage = 
                power *
                attackMultiplier *
                defenseMultiplier * 
                criticalMultiplier *
                defendMultiplier *
                affinityMultiplier *
                randomnessMultiplier;

            CalculatedDamageResult result = new CalculatedDamageResult()
            {
                Damage = Mathf.FloorToInt(finalDamage),
                Type = attackStatType,
                Element = element,
                IsCritical = isCritical
            };
            return result;
        }
    }
}
