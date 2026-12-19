using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    [System.Serializable]
    public class BuffableFloat : ISerializationCallbackReceiver
    {
        public class Buffs
        {
            public List<float> Multipliers = new();
            public float FlatIncrease;
        }

        [field: SerializeField] public float BaseValue { get; private set; }
        [ShowInInspector] private float _floatValue => GetFloatValue();
        [ShowInInspector] private float _intValue => GetIntValue();
    
        private SortedDictionary<int, Dictionary<object, Buffs>> buffsDictionary = new();

        public BuffableFloat(float baseValue)
        {
            BaseValue = baseValue;
            buffsDictionary = new();
        }

        public void SetBaseValue(float newBaseValue)
        {
            BaseValue = newBaseValue;
        }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            // Ensures dictionary is initialized after deserialization
            buffsDictionary ??= new SortedDictionary<int, Dictionary<object, Buffs>>();
        }

        /// <summary>
        /// Adds a multiplier associated with a source object in the specified layer.
        /// </summary>
        /// <param name="multiplier">The multiplier to apply</param>
        /// <param name="source">The object to associate with the multiplier.</param>
        /// <param name="layer">The layer to apply the buff in. Lower layers are applied first.</param>
        public void AddMultiplier(float multiplier, object source, int layer = 0)
        {
            GetOrCreateBuffs(source, layer).Multipliers.Add(multiplier);
        }

        /// <summary>
        /// Removes one matching multiplier associated with the source object in the specified layer.
        /// </summary>
        /// <param name="multiplier">The multiplier to remove.</param>
        /// <param name="source">The object associated with the multiplier.</param>
        /// <param name="layer">The layer containing the multiplier to remove.</param>
        public void RemoveMultiplier(float multiplier, object source, int layer = 0)
        {
            if (buffsDictionary.TryGetValue(layer, out var layerBuffs) &&
                layerBuffs.TryGetValue(source, out var buffs))
                buffs.Multipliers.Remove(multiplier);
        }

        /// <summary>
        /// Adds to the flat amount associated with a source object in the specified layer.
        /// </summary>
        /// <param name="amount">The flat amount to apply</param>
        /// <param name="source">The object to associate with the flat amount.</param>
        /// <param name="layer">The layer to apply the buff in. Lower layers are applied first.</param>
        public void AddFlatAmount(float amount, object source, int layer = 0)
        {
            GetOrCreateBuffs(source, layer).FlatIncrease += amount;
        }

        private Buffs GetOrCreateBuffs(object source, int layer)
        {
            if (!buffsDictionary.TryGetValue(layer, out var layerBuffs))
            {
                layerBuffs = new Dictionary<object, Buffs>();
                buffsDictionary.Add(layer, layerBuffs);
            }

            if (!layerBuffs.TryGetValue(source, out var buffs))
            {
                buffs = new Buffs();
                layerBuffs.Add(source, buffs);
            }

            return buffs;
        }

        /// <summary>
        /// Removes all multipliers associated with the source object across all layers.
        /// </summary>
        /// <param name="source">The object whose multipliers should be removed.</param>
        public void ClearMultipliersFromSource(object source)
        {
            foreach (var layerBuffs in buffsDictionary.Values)
            {
                if (layerBuffs.TryGetValue(source, out var buffs))
                    buffs.Multipliers.Clear();
            }
        }

        /// <summary>
        /// Removes all flat increases associated with the source object across all layers.
        /// </summary>
        /// <param name="source">The object whose flat increases should be removed.</param>
        public void ClearFlatIncreaseFromSource(object source)
        {
            foreach (var layerBuffs in buffsDictionary.Values)
            {
                if (layerBuffs.TryGetValue(source, out var buffs))
                    buffs.FlatIncrease = 0;
            }
        }

        /// <summary>
        /// Removes all buffs associated with the source object across all layers.
        /// </summary>
        /// <param name="source">The object whose buffs should be removed.</param>
        public void ClearBuffsFromSource(object source)
        {
            foreach (var layerBuffs in buffsDictionary.Values)
                layerBuffs.Remove(source);
        }

        /// <summary>
        /// Removes all the buffs on this stat
        /// </summary>
        public void ClearAllBuffs()
        {
            buffsDictionary.Clear();
        }

        /// <summary>
        /// Applies layers in ascending order, multiplying before adding flat amounts within each layer.
        /// </summary>
        public float GetFloatValue()
        {
            float finalValue = BaseValue;
            foreach (var layerBuffs in buffsDictionary.Values)
            {
                // Apply this layer's multipliers first.
                foreach (Buffs buffs in layerBuffs.Values)
                {
                    foreach (float multiplier in buffs.Multipliers)
                        finalValue *= multiplier;
                }

                // Then apply this layer's flat increases before moving to the next layer.
                foreach (Buffs buffs in layerBuffs.Values)
                    finalValue += buffs.FlatIncrease;
            }
            return finalValue;
        }

        /// <summary>
        /// Rounds the final value of the stat to the nearest int.
        /// </summary>
        /// <returns>The rounded int value of the stat.</returns>
        public int GetIntValue()
        {
            return Mathf.RoundToInt(GetFloatValue());
        }

        /// <summary>
        /// Gets the product of all multipliers in the specified layer.
        /// </summary>
        /// <param name="layer">The layer to inspect. Defaults to layer 0.</param>
        /// <returns>The layer's multiplier, or 1 if the layer has no buffs.</returns>
        public float GetTotalMultiplier(int layer = 0)
        {
            float finalMultiplier = 1f;
            if (!buffsDictionary.TryGetValue(layer, out var layerBuffs)) return finalMultiplier;
            foreach (Buffs buffs in layerBuffs.Values)
            {
                foreach (float multiplier in buffs.Multipliers)
                {
                    finalMultiplier *= multiplier;
                }
            }
            return finalMultiplier;
        }

        /// <summary>
        /// Gets the sum of all flat increases in the specified layer.
        /// </summary>
        /// <param name="layer">The layer to inspect. Defaults to layer 0.</param>
        /// <returns>The layer's flat increase, or 0 if the layer has no buffs.</returns>
        public float GetTotalFlatIncrease(int layer = 0)
        {
            float finalIncrease = 0;
            if (!buffsDictionary.TryGetValue(layer, out var layerBuffs)) return finalIncrease;
            foreach (Buffs buffs in layerBuffs.Values)
            {
                finalIncrease += buffs.FlatIncrease;
            }
            return finalIncrease;
        }
    }
}
