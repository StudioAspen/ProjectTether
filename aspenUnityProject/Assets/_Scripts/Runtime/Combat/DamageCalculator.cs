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
        public CalculatedDamageResult CalculatedResult;
        public int AppliedDamage;

        public Unit Target { get; }
        public CombatCause Cause { get; }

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
    }

    public static class DamageCalculator
    {
        public static CalculatedDamageResult CalculateDamage(CombatManager combatManager, Unit target, float damage, AttackStatType attackStatType, Element element)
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

            CalculatedDamageResult result = new CalculatedDamageResult()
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
