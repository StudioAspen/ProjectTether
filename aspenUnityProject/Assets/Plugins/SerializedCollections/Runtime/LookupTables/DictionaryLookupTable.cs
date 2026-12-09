using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AYellowpaper.SerializedCollections
{
    internal class DictionaryLookupTable<TKey, TValue> : IKeyable
    {
        private SerializedDictionary<TKey, TValue> _dictionary;
        private Dictionary<TKey, List<int>> _occurences = new Dictionary<TKey, List<int>>();

        private static readonly List<int> EmptyList = new List<int>();

        public IEnumerable Keys => _dictionary.Keys;

        public DictionaryLookupTable(SerializedDictionary<TKey, TValue> dictionary)
        {
            _dictionary = dictionary;
        }

        public IReadOnlyList<int> GetOccurences(object key)
        {
            if (key is TKey castKey && _occurences.TryGetValue(castKey, out var list))
                return list;

            return EmptyList;
        }

        public void RecalculateOccurences()
        {
            _occurences.Clear();

            int count = _dictionary._serializedList.Count;
            for (int i = 0; i < count; i++)
            {
                var kvp = _dictionary._serializedList[i];
                if (!SerializedCollectionsUtility.IsValidKey(kvp.Key))
                    continue;

                if (!_occurences.ContainsKey(kvp.Key))
                    _occurences.Add(kvp.Key, new List<int>() { i });
                else
                    _occurences[kvp.Key].Add(i);
            }
        }

        public void RemoveKey(object key)
        {
            for (int i = _dictionary._serializedList.Count - 1; i >= 0; i--)
            {
                var dictKey = _dictionary._serializedList[i].Key;
                if (SerializedCollectionsUtility.KeysAreEqual(dictKey, key))
                    _dictionary._serializedList.RemoveAt(i);
            }
        }

        public void RemoveAt(int index)
        {
            _dictionary._serializedList.RemoveAt(index);
        }

        public object GetKeyAt(int index)
        {
            return _dictionary._serializedList[index];
        }

        public int GetCount()
        {
            return _dictionary._serializedList.Count;
        }

        public void RemoveDuplicates()
        {
            _dictionary._serializedList = _dictionary._serializedList
                .GroupBy(x => x.Key)
                .Where(x => SerializedCollectionsUtility.IsValidKey(x.Key))
                .Select(x => x.First()).ToList();
        }

        public void AddKey(object key)
        {
            var entry = new SerializedKeyValuePair<TKey, TValue>();
            entry.Key = (TKey) key;
            _dictionary._serializedList.Add(entry);
        }

#if UNITY_EDITOR
        public bool SynchronizeEnumKeys()
        {
            // Only auto-populated dictionaries have a saved enum schema. This also works
            // during Unity's serialization callbacks, without touching any Editor APIs.
            if (!typeof(TKey).IsEnum || (!_dictionary._autoPopulateEnum && _dictionary._enumKeyNames.Count == 0))
                return false;

            // Existing assets predate the opt-in flag but already contain name tracking.
            bool trackingChanged = !_dictionary._autoPopulateEnum;
            _dictionary._autoPopulateEnum = true;
            GetEnumSchema(out var names, out var values);
            if (names.SequenceEqual(_dictionary._enumKeyNames) &&
                values.SequenceEqual(_dictionary._enumKeyValues))
                return trackingChanged;

            _dictionary._serializedList = SynchronizeEnumEntries(_dictionary._serializedList, names, values);
            _dictionary._enumKeyNames = names;
            _dictionary._enumKeyValues = values;
            return true;
        }

        private static void GetEnumSchema(out List<string> names, out List<TKey> values)
        {
            var fields = typeof(TKey).IsEnum
                ? typeof(TKey).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                    .OrderBy(field => field.MetadataToken).ToArray()
                : new System.Reflection.FieldInfo[0];
            names = fields.Select(field => field.Name).ToList();
            values = fields.Select(field => (TKey)field.GetValue(null)).ToList();
        }

        public bool ApplyEditorSettings(SerializedDictionaryAttribute settings, System.Action beforeChange)
        {
            if (settings == null)
                return false;

            bool clearEnumSchema = !settings.AutoPopulateEnum &&
                (_dictionary._autoPopulateEnum || _dictionary._enumKeyNames.Count > 0);
            if (!settings.AutoPopulateEnum && settings.Order == SerializedDictionaryOrder.Manual && !clearEnumSchema)
                return false;

            var entries = new List<SerializedKeyValuePair<TKey, TValue>>(_dictionary._serializedList);
            GetEnumSchema(out var enumNames, out var enumValues);
            var enumKeys = enumValues.Distinct().ToArray();
            bool synchronizeEnum = settings.AutoPopulateEnum && typeof(TKey).IsEnum;
            bool trackingChanged = synchronizeEnum != _dictionary._autoPopulateEnum;
            bool schemaChanged = synchronizeEnum &&
                (!enumNames.SequenceEqual(_dictionary._enumKeyNames) ||
                 !enumValues.SequenceEqual(_dictionary._enumKeyValues));

            if (synchronizeEnum)
                entries = SynchronizeEnumEntries(entries, enumNames, enumValues);

            switch (settings.Order)
            {
                case SerializedDictionaryOrder.KeyAscending:
                    entries = entries.OrderBy(entry => entry.Key, GetKeyComparer()).ToList();
                    break;
                case SerializedDictionaryOrder.KeyDescending:
                    entries = entries.OrderByDescending(entry => entry.Key, GetKeyComparer()).ToList();
                    break;
                case SerializedDictionaryOrder.EnumDeclaration when typeof(TKey).IsEnum:
                    var enumOrder = enumKeys.Select((key, index) => (key, index)).ToDictionary(pair => pair.key, pair => pair.index);
                    entries = entries.OrderBy(entry => enumOrder.TryGetValue(entry.Key, out int index) ? index : int.MaxValue).ToList();
                    break;
            }

            if (!schemaChanged && !clearEnumSchema && !trackingChanged && entries.SequenceEqual(_dictionary._serializedList))
                return false;

            beforeChange?.Invoke();
            _dictionary._serializedList = entries;
            _dictionary._autoPopulateEnum = synchronizeEnum;
            if (synchronizeEnum)
            {
                _dictionary._enumKeyNames = enumNames;
                _dictionary._enumKeyValues = enumValues;
            }
            else if (clearEnumSchema)
            {
                _dictionary._enumKeyNames.Clear();
                _dictionary._enumKeyValues.Clear();
            }
            _dictionary.OnAfterDeserialize();
            return true;
        }

        private List<SerializedKeyValuePair<TKey, TValue>> SynchronizeEnumEntries(
            List<SerializedKeyValuePair<TKey, TValue>> entries, List<string> names, List<TKey> values)
        {
            var currentByName = names.Select((name, index) => (name, value: values[index]))
                .ToDictionary(pair => pair.name, pair => pair.value);
            var validKeys = new HashSet<TKey>(values);
            var previousByValue = _dictionary._enumKeyValues
                .Select((value, index) => (value, name: _dictionary._enumKeyNames[index]))
                .GroupBy(pair => pair.value).ToDictionary(group => group.Key, group => group.Select(pair => pair.name));
            var result = new List<SerializedKeyValuePair<TKey, TValue>>();
            var seen = new HashSet<TKey>();
            foreach (var entry in entries)
            {
                var key = entry.Key;
                if (previousByValue.TryGetValue(key, out var oldNames))
                {
                    var survivingName = oldNames.FirstOrDefault(currentByName.ContainsKey);
                    // Names identify entries. Never give a deleted member's value to a new
                    // member just because it now has the same implicit numeric value.
                    if (survivingName == null)
                        continue;
                    key = currentByName[survivingName];
                }
                else if (previousByValue.Count > 0)
                    continue;

                if (validKeys.Contains(key) && seen.Add(key))
                    result.Add(new SerializedKeyValuePair<TKey, TValue>(key, entry.Value));
            }

            foreach (var key in values)
            {
                if (seen.Add(key))
                    result.Add(new SerializedKeyValuePair<TKey, TValue>(key, default));
            }

            return result;
        }

        private static IComparer<TKey> GetKeyComparer()
        {
            if (typeof(TKey) == typeof(string))
                return (IComparer<TKey>)System.StringComparer.Ordinal;
            if (typeof(System.IComparable).IsAssignableFrom(typeof(TKey)) ||
                typeof(System.IComparable<TKey>).IsAssignableFrom(typeof(TKey)))
                return Comparer<TKey>.Default;

            return Comparer<TKey>.Create((left, right) =>
                System.StringComparer.Ordinal.Compare(left?.ToString(), right?.ToString()));
        }
#endif
    }
}
