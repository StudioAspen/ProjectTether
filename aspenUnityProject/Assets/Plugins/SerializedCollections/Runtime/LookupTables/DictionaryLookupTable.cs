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
            var enumKeys = typeof(TKey).IsEnum
                ? typeof(TKey).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                    .OrderBy(field => field.MetadataToken).Select(field => (TKey)field.GetValue(null)).Distinct().ToArray()
                : new TKey[0];

            if (settings.AutoPopulateEnum)
            {
                var existingKeys = new HashSet<TKey>(entries.Select(entry => entry.Key));
                foreach (var key in enumKeys)
                {
                    if (existingKeys.Add(key))
                        entries.Add(new SerializedKeyValuePair<TKey, TValue>(key, default));
                }
            }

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

            if (entries.SequenceEqual(_dictionary._serializedList))
                return false;

            beforeChange?.Invoke();
            _dictionary._serializedList = entries;
            _dictionary.OnAfterDeserialize();
            return true;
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
