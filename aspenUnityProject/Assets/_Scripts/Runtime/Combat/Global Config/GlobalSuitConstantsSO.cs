using UnityEngine;

namespace _Scripts.Runtime.Combat.Global_Config
{
    [CreateAssetMenu(fileName = "Global Suit Constants", menuName = "Scriptable Objects/Combat/Global/Suit Constants")]
    public class GlobalSuitConstantsSO : ScriptableObject
    {
        [field: SerializeField, Min(0)] public int BaseMaxAbilityCapacity { get; private set; } = 6;
        [field: SerializeField, Min(0)] public int BaseMaxPassiveCapacity { get; private set; } = 2;
        [field: SerializeField, Min(0)] public int BaseEnergyValue { get; private set; } = 50;
    }
}