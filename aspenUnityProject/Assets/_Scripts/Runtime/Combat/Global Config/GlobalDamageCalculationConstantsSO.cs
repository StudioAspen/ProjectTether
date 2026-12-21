using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Global_Config
{
    [CreateAssetMenu(fileName = "Global Damage Calculation Constants", menuName = "Scriptable Objects/Combat/Global/Damage Calculation Constants")]
    public class GlobalDamageCalculationConstantsSO : ScriptableObject
    {
        [field: SerializeField, Min(1)] public float AttackDoubleDamagePoint { get; private set; } = 50f;
        [field: SerializeField, Min(1)] public float DefenseHalfDamagePoint { get; private set; } = 50f;
        
        [field: SerializeField, Min(float.Epsilon)] public float DefendMultiplier { get; private set; } = 0.5f;
        
        [field: SerializeField, Min(0f), MaxValue(1f)] public float DefaultCriticalChance { get; private set; } = 0.05f;
        [field: SerializeField, Min(float.Epsilon)] public float CriticalMultiplier { get; private set; } = 2f;
        
        [field: SerializeField] public Vector2 DamageRandomnessMultiplier { get; private set; } = new Vector2(0.9f, 1.1f);
    }
}