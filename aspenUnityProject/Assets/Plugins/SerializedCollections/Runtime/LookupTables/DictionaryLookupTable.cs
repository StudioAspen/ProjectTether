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
        public bool ApplyEditorSettings(SerializedDictionaryAttribute settings, System.Action beforeChange)
        {
            if (settings == null || (!settings.AutoPopulateEnum && settings.Order == SerializedDictionaryOrder.Manual))
                return false;

            var entries = new List<SerializedKeyValuePair<TKey, TValue>>(_dictionary._serializedList);
            var enumFields = typeof(TKey).IsEnum
                ? typeof(TKey).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                    .OrderBy(field => field.MetadataToken).ToArray()
                : new System.Reflection.FieldInfo[0];
            var enumNames = enumFields.Select(field => field.Name).ToList();
            var enumValues = enumFields.Select(field => (TKey)field.GetValue(null)).ToList();
            var enumKeys = enumValues.Distinct().ToArray();
            bool synchronizeEnum = settings.AutoPopulateEnum && typeof(TKey).IsEnum;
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

            if (!schemaChanged && entries.SequenceEqual(_dictionary._serializedList))
                return false;

            beforeChange?.Invoke();
            _dictionary._serializedList = entries;
            if (synchronizeEnum)
            {
                _dictionary._enumKeyNames = enumNames;
                _dictionary._enumKeyValues = enumValues;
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
            var previousNames = new HashSet<string>(_dictionary._enumKeyNames);
            var previousByValue = _dictionary._enumKeyValues
                .Select((value, index) => (value, name: _dictionary._enumKeyNames[index]))
                .GroupBy(pair => pair.value).ToDictionary(group => group.Key, group => group.Select(pair => pair.name));
            // A new name at the same numeric key is treated as a rename. A surviving name
            // that moved into a removed member's numeric key must keep its own value instead.
            var renamedKeys = new HashSet<TKey>(names.Select((name, index) => (name, value: values[index]))
                .Where(pair => !previousNames.Contains(pair.name)).Select(pair => pair.value));
            var result = new List<SerializedKeyValuePair<TKey, TValue>>();
            var seen = new HashSet<TKey>();
            foreach (var entry in entries)
            {
                var key = entry.Key;
                if (previousByValue.TryGetValue(key, out var oldNames))
                {
                    var survivingName = oldNames.FirstOrDefault(currentByName.ContainsKey);
                    if (survivingName != null)
                        key = currentByName[survivingName];
                    else if (!renamedKeys.Contains(key))
                        continue;
                }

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
