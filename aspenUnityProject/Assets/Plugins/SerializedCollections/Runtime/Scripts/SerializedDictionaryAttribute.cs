using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace AYellowpaper.SerializedCollections
{
    public enum SerializedDictionaryOrder
    {
        Manual,
        KeyAscending,
        KeyDescending,
        /// <summary>Enum source declaration order, independent of the numeric values.</summary>
        EnumDeclaration
    }

    [Conditional("UNITY_EDITOR")]
    public class SerializedDictionaryAttribute : Attribute
    {
        public readonly string KeyName;
        public readonly string ValueName;

        /// <summary>Automatic ordering disables drag reordering; non-comparable keys sort by their text.</summary>
        public SerializedDictionaryOrder Order { get; set; } = SerializedDictionaryOrder.Manual;
        public bool AllowReorder { get; set; } = true;
        public bool AllowAdd { get; set; } = true;
        public bool AllowRemove { get; set; } = true;
        public bool ReadOnlyKeys { get; set; }

        /// <summary>
        /// Add missing enum members with default values, remove obsolete/duplicate keys, and
        /// preserve values by member name across insertions, removals, and reordering.
        /// Name tracking begins on the first inspection. Once tracked, mappings also migrate
        /// automatically on deserialization and before saving/building, without inspection.
        /// Renaming a member treats it as new; transfer its value explicitly before renaming.
        /// </summary>
        public bool AutoPopulateEnum { get; set; }

        public SerializedDictionaryAttribute(string keyName = null, string valueName = null)
        {
            KeyName = keyName;
            ValueName = valueName;
        }
    }
}
