using System.Collections.Generic;
using _Scripts.Runtime.Combat.Global_Config;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    public class Suit
    {
        private readonly GlobalSuitConstantsSO _constants;
        
        private List<ClassData> _unlockedClasses = new();
        public IReadOnlyList<ClassData> UnlockedClasses => _unlockedClasses;
        
        public ClassData EquippedClassData { get; private set; }
        
        private List<StatusEffect<Unit>> _innatePassiveEffectInstances = new();

        public readonly BuffableFloat MaxAbilityCapacity = null;
        public int CurrentAbilityCapacity { get; private set; } = 0;
        private List<Ability> _equippedAbilities = new();
        public IReadOnlyList<Ability> EquippedAbilities => _equippedAbilities;
        
        public readonly BuffableFloat MaxPassiveCapacity = null;
        public int CurrentPassiveCapacity { get; private set; } = 0;
        private List<Passive> _equippedPassives = new();
        public IReadOnlyList<Passive> EquippedPassives => _equippedPassives;
        private Dictionary<Passive, List<StatusEffect<Unit>>> _equippedPassiveEffectInstances = new();
        
        public readonly BuffableFloat MaxEnergy = null;
        public int CurrentEnergy { get; private set; } = 0;

        public Suit(GlobalSuitConstantsSO constants)
        {
            _constants = constants;

            MaxAbilityCapacity = new BuffableFloat(constants.BaseMaxAbilityCapacity);
            MaxPassiveCapacity = new BuffableFloat(constants.BaseMaxPassiveCapacity);
            MaxEnergy = new BuffableFloat(constants.BaseEnergyValue);
        }
        
        public void UnlockClass(ClassData classData)
        {
            if (classData == null)
                return;

            if (_unlockedClasses.Contains(classData))
                return;
            
            _unlockedClasses.Add(classData);
        }

        public bool CanEquipClass(ClassData classData)
        {
            if (classData == null)
                return false;

            if (!_unlockedClasses.Contains(classData))
                return false;

            if (ReferenceEquals(classData, EquippedClassData))
                return false;
            
            return true;
        }
        
        public void EquipClass(ClassData classData)
        {
            if (!CanEquipClass(classData))
                return;
            
            UnequipCurrentClass();
            EquippedClassData = classData;
            
            // Apply bonus energy
            MaxEnergy.AddFlatAmount(classData.BonusEnergy, classData);
        }

        private void UnequipCurrentClass()
        {
            if (EquippedClassData == null)
                return;
            
            // Remove bonus energy
            MaxEnergy.ClearBuffsFromSource(EquippedClassData);
            
            EquippedClassData = null;
        }

        public bool CanEquipAbility(ClassData classData, Ability ability)
        {
            if (classData == null || ability == null)
                return false;

            if (CurrentAbilityCapacity >= MaxAbilityCapacity.GetIntValue())
                return false;
            
            if (CurrentAbilityCapacity + ability.CapacityCost > MaxAbilityCapacity.GetIntValue())
                return false;
            
            // Can only equip passives from unlocked classes
            if (!_unlockedClasses.Contains(classData))
                return false;

            return true;
        }
        
        public void EquipAbility(ClassData classData, Ability ability)
        {
            if (!CanEquipAbility(classData, ability))
                return;
            
            _equippedAbilities.Add(ability);
            CurrentPassiveCapacity += ability.CapacityCost;
        }

        public void UnequipAbility(Ability ability)
        {
            if (ability == null)
                return;

            if (!_equippedAbilities.Remove(ability))
                return;
        }
        
        public bool CanEquipPassive(ClassData classData, Passive passive)
        {
            if (classData == null || passive == null)
                return false;

            if (CurrentPassiveCapacity >= MaxPassiveCapacity.GetIntValue())
                return false;
            
            if (CurrentPassiveCapacity + passive.CapacityCost > MaxPassiveCapacity.GetIntValue())
                return false;
            
            // Can only equip passives from unlocked classes
            if (!_unlockedClasses.Contains(classData))
                return false;

            return true;
        }
        
        public void EquipPassive(ClassData classData, Passive passive)
        {
            if (!CanEquipPassive(classData, passive))
                return;
            
            _equippedPassives.Add(passive);
            CurrentPassiveCapacity += passive.CapacityCost;
        }

        public void UnequipPassive(Passive passive)
        {
            if (passive == null)
                return;

            if (!_equippedPassives.Remove(passive))
                return;
        }
        
        public void ApplyStatsToUnit(Unit unit)
        {
            // Apply all bonus stats
            foreach (Stat stat in EquippedClassData.BonusStats.Keys)
            {
                int bonus = EquippedClassData.BonusStats[stat];
                unit.Stats[stat].AddFlatAmount(bonus, EquippedClassData);
            }
            
            // Apply stat proficiency at the end
            foreach (Stat stat in EquippedClassData.StatProficiencies.Keys)
            {
                Tier tier = EquippedClassData.StatProficiencies[stat];
                float multiplier = unit.CombatManager.Config.TierMultipliers.Multipliers[tier];
                unit.Stats[stat].AddMultiplier(multiplier, EquippedClassData, 1);
            }
        }

        /// <summary>
        /// Applies passive effects after the unit and combat systems have been initialized.
        /// </summary>
        public void ApplyPassiveEffectsToUnit(Unit unit)
        {
            // Apply innate passive effects
            Passive innatePassive = EquippedClassData.InnatePassive.Object;
            if (innatePassive != null)
            {
                foreach (var effect in innatePassive.SelfUnitEffects)
                    _innatePassiveEffectInstances.Add(unit.StatusEffects.ApplyStatusEffect(effect, new PassiveCause(unit, innatePassive)));
            }
            
            // Apply regular passive effects
            foreach (Passive passive in _equippedPassives)
            {
                foreach (var effect in passive.SelfUnitEffects)
                {
                    if (!_equippedPassiveEffectInstances.TryGetValue(passive, out var effectInstances))
                    {
                        effectInstances = new();
                        _equippedPassiveEffectInstances.Add(passive, effectInstances);
                    }
                    
                    effectInstances.Add(unit.StatusEffects.ApplyStatusEffect(effect, new PassiveCause(unit, passive)));
                }
            }
        }

        public void RemoveFromUnit(Unit unit)
        {
            // Remove all class buffs
            foreach (Stat stat in unit.Stats.Keys)
                unit.Stats[stat].ClearBuffsFromSource(EquippedClassData);
            
            // Remove innate passive effects
            foreach (var effect in _innatePassiveEffectInstances)
                unit.StatusEffects.RemoveStatusEffect(effect);
            _innatePassiveEffectInstances.Clear();
            
            // Remove regular passive effects
            foreach (Passive passive in _equippedPassiveEffectInstances.Keys)
            {
                foreach (var effect in _equippedPassiveEffectInstances[passive])
                    unit.StatusEffects.RemoveStatusEffect(effect);
            }
            _equippedPassiveEffectInstances.Clear();
        }

        public void RefillEnergyToMax()
        {
            CurrentEnergy = MaxEnergy.GetIntValue();
        }

        public void RegenerateEnergy(int amount)
        {
            if (amount <= 0)
                return;
            
            if (CurrentEnergy >= MaxEnergy.GetIntValue())
                return;
            
            CurrentEnergy = Mathf.Clamp(CurrentEnergy + amount, 0, MaxEnergy.GetIntValue());
        }
        
        public bool CanUseAbility(Ability ability, bool requireFullCost = true)
        {
            if (ability == null)
                return false;

            bool isClassAbility = ReferenceEquals(ability, EquippedClassData?.BasicAttackAbility?.Object) ||
                                  ReferenceEquals(ability, EquippedClassData?.DefendAbility?.Object);
            if (!isClassAbility && !_equippedAbilities.Contains(ability))
                return false;

            if (!requireFullCost)
                return true;
            
            if (CurrentEnergy - ability.EnergyCost < 0)
                return false;

            return true;
        }

        public bool TryConsumeAbilityCost(Ability ability, bool requireFullCost = true)
        {
            if (!CanUseAbility(ability, requireFullCost))
                return false;
            
            CurrentEnergy = Mathf.Clamp(CurrentEnergy - ability.EnergyCost, 0, MaxEnergy.GetIntValue());
            return true;
        }
    }
}
