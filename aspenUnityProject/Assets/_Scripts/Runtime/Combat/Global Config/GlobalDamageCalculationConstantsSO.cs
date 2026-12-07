using UnityEngine;

namespace _Scripts.Runtime.Combat.Global_Config
{
    [CreateAssetMenu(fileName = "Global Damage Calculation Constants", menuName = "Scriptable Objects/Combat/Global/Damage Calculation Constants")]
    public class GlobalDamageCalculationConstantsSO : ScriptableObject
    {
        [field: SerializeField] public float DefenseHalfDamagePoint { get; private set; } = 166f;
        [field: SerializeField] public float BlockMultiplier { get; private set; } = 0.5f;
        [field: SerializeField] public float CriticalMultiplier { get; private set; } = 2f;
        [field: SerializeField] public Vector2 DamageRandomnessMultiplier { get; private set; } = new Vector2(0.9f, 1.1f);
    }
}