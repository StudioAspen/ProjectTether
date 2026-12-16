using System.Collections.Generic;
using AYellowpaper.SerializedCollections;
using Unity.Cinemachine;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Presentation
{
    [CreateAssetMenu(fileName = "Impact Presentation Config", menuName = "Scriptable Objects/Combat/Presentation/Impact Presentation Config")]
    public class ImpactPresentationConfigSO : ScriptableObject
    {
        [System.Serializable]
        public struct DamageImpactConfig
        {
            public GameObject VfxPrefab;
            public CameraShakeImpulseSettings CameraShakeImpulseSettings;
        }

        [System.Serializable]
        public struct DamageImpactConfigs
        {
            public DamageImpactConfig RegularConfig;
            public DamageImpactConfig CriticalConfig;
        }
        
        [SerializeField, SerializedDictionary("Element", "Vfx Prefabs",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Element, DamageImpactConfigs> _damageVfxPrefabs = new();
        public IReadOnlyDictionary<Element, DamageImpactConfigs> DamageVfxPrefabs => _damageVfxPrefabs;

        [field: SerializeField] public GameObject HealVfxPrefab { get; private set; }
        
        public void PlayDamageImpact(ResolvedDamageResult damageResult, Vector3 position, CinemachineImpulseSource impulseSource)
        {
            DamageImpactConfigs configs = _damageVfxPrefabs[damageResult.CalculatedResult.Element];
            DamageImpactConfig config = damageResult.CalculatedResult.IsCritical ? configs.CriticalConfig : configs.RegularConfig;
            
            GameObject vfx = Instantiate(config.VfxPrefab, position, Quaternion.identity);
            GameObject.Destroy(vfx, 5f);
            
            CameraShakeImpulseSettings shakeSettings = config.CameraShakeImpulseSettings;
            impulseSource.ImpulseDefinition.TimeEnvelope.SustainTime = shakeSettings.Duration;
            impulseSource.ImpulseDefinition.TimeEnvelope.DecayTime = shakeSettings.DecayTime;
            impulseSource.ImpulseDefinition.AmplitudeGain = shakeSettings.Amplitude;
            impulseSource.ImpulseDefinition.FrequencyGain = shakeSettings.Frequency;
            impulseSource.GenerateImpulse();
        }

        public void PlayHealImpact(Vector3 position)
        {
            GameObject vfx = Instantiate(HealVfxPrefab, position, Quaternion.identity);
            GameObject.Destroy(vfx, 5f);
        }
    }
}