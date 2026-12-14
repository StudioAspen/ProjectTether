using UnityEngine;

namespace _Scripts.Runtime.Combat.Global_Config
{
    [CreateAssetMenu(fileName = "Global AI Threat Values", menuName = "Scriptable Objects/Combat/Global/AI Threat Values")]
    public class GlobalThreatValuesSO : ScriptableObject
    {
        [field: SerializeField] public float StatThreatValue { get; private set; } = 0.1f;
        [field: SerializeField] public float MissingHealthThreatValue { get; private set; } = -0.1f;
        [field: SerializeField] public float LowHealthThresholdPercent { get; private set; } = 0.25f;
        [field: SerializeField] public float LowHealthThreatValue { get; private set; } = 5f;
        [field: SerializeField] public float DamageDealtThreatValue { get; private set; } = 0.2f;
        [field: SerializeField] public float OutgoingHealDoneThreatValue { get; private set; } = 0.2f;
    }
}