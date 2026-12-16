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

        [field: SerializeField] public GameObject HealVfxPrefab { get; private set; }
        [field: SerializeField] public Color HealNumberColor { get; private set; } = Color.green;
        
        [field: Header("Damage Number")]
        [field: SerializeField] public DamageNumber DamageNumberPrefab { get; private set; }
        [field: SerializeField] public float DamageNumberSpawnRadius { get; private set; } = 1f;
        [field: SerializeField] public Vector2 DamageNumberTextSizeRange { get; private set; } = new Vector2(10f, 20f);
        [field: SerializeField] public Vector2Int DamageRange { get; private set; } = new Vector2Int(0, 1000);
        [SerializeField, SerializedDictionary("Element", "Color",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Element, Color> _damageNumberColors = new();
        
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
            
            SpawnDamageNumber(damageResult.CalculatedResult.Damage, position, _damageNumberColors[damageResult.CalculatedResult.Element]);
        }

        public void PlayHealImpact(int healAmount, Vector3 position)
        {
            GameObject vfx = Instantiate(HealVfxPrefab, position, Quaternion.identity);
            GameObject.Destroy(vfx, 5f);
            
            SpawnDamageNumber(healAmount, position, HealNumberColor);
        }

        private void SpawnDamageNumber(int number, Vector3 center, Color color)
        {
            Vector3 damageNumberSpawnPosition = center + Random.insideUnitSphere * DamageNumberSpawnRadius;
            float textSize = Mathf.Lerp(DamageNumberTextSizeRange.x, DamageNumberTextSizeRange.y, Mathf.InverseLerp(DamageRange.x, DamageRange.y, number));
            DamageNumber.Spawn(DamageNumberPrefab, damageNumberSpawnPosition, number, color, textSize);
        }
    }
}