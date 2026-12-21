using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Encounter;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Global_Config
{
    [CreateAssetMenu(fileName = "Global Config", menuName = "Scriptable Objects/Combat/Global/Config")]
    public class GlobalConfigSO : ScriptableObject
    {
        [field: SerializeField, Required, InlineEditor(InlineEditorObjectFieldModes.Foldout), FoldoutGroup("Configs")] 
        public GlobalTierMultipliersSO TierMultipliers { get; private set; }
        
        [field: SerializeField, Required, InlineEditor(InlineEditorObjectFieldModes.Foldout), FoldoutGroup("Configs")] 
        public GlobalAffinityMultipliersSO AffinityMultipliers { get; private set; }
        
        [field: SerializeField, Required, InlineEditor(InlineEditorObjectFieldModes.Foldout), FoldoutGroup("Configs")] 
        public GlobalDamageCalculationConstantsSO DamageCalculationConstants { get; private set; }
        
        [field: SerializeField, Required, InlineEditor(InlineEditorObjectFieldModes.Foldout), FoldoutGroup("Configs")] 
        public GlobalUnitTurnPrioritySO UnitTurnPriority { get; private set; }
        
        [field: SerializeField, Required, InlineEditor(InlineEditorObjectFieldModes.Foldout), FoldoutGroup("Configs")] 
        public GlobalThreatValuesSO ThreatValues { get; private set; }
        
        [field: SerializeField, Required, InlineEditor(InlineEditorObjectFieldModes.Foldout), FoldoutGroup("Configs")] 
        public GlobalSuitConstantsSO SuitConstants { get; private set; }

        [field: SerializeField, Min(1), FoldoutGroup("Configs"), Tooltip("Max HP gained per Health stat point.")]
        public int HealthPerStatPoint { get; private set; } = 10;

        [field: SerializeField, Min(1), FoldoutGroup("Configs"), Tooltip("Max Energy gained per Energy stat point.")]
        public int EnergyPerStatPoint { get; private set; } = 10;
        
        [field: SerializeField, Min(5), InfoBox("Must be greater than the intended display queue size"), FoldoutGroup("Configs")] 
        public int PredictedTurnsPerUnit { get; private set; } = 10;
        
        [field: Header("Fallbacks")]
        [field: SerializeField, Required] public EncounterDataSO FallbackEncounterData { get; private set; }
        [field: SerializeField, Required] public AbilityAssetSO DefaultBasicAttackAbility { get; private set; }
        [field: SerializeField, Required] public AbilityAssetSO DefaultDefendAbility { get; private set; }
    }
}
