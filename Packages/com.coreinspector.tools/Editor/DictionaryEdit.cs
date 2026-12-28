using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CoreInspector
{
    internal sealed class DictionaryEdit
    {
        private readonly object originalKey;
        private readonly object originalValue;
        private readonly IDictionary source;
        internal object Key;
        internal NestedDraft Root { get; }
        internal object Value { get => Root.Value; set => Root.Replace(value); }

        internal DictionaryEdit(IDictionary map, Type[] types, object key = null)
        {
            source = map;
            originalKey = key;
            originalValue = key == null ? null : map[key];
            Key = key ?? Default(types[0]);
            Root = new NestedDraft(types[1], key == null ? Default(types[1]) : originalValue);
        }

        private static object Default(Type type) =>
            type.IsValueType ? Activator.CreateInstance(type) : type == typeof(string) ? "" : null;

        internal static bool Locked(Object owner, FieldInfo field) =>
            field.IsInitOnly || field.IsDefined(typeof(ReadOnlyAttribute)) ||
            PrefabUtility.IsPartOfPrefabInstance(owner);

        internal string Apply(Object owner, FieldInfo field, bool delete = false)
        {
            if (Locked(owner, field)) return "This dictionary is read-only.";
            var map = (IDictionary)field.GetValue(owner);
            if (!ReferenceEquals(map, source) || (originalKey != null &&
                (!map.Contains(originalKey) || !Equals(map[originalKey], originalValue))))
                return "The entry changed. Cancel and reopen it.";

            if (delete && originalKey == null) return "Select an existing entry.";
            if (!delete && (Key == null || Key is Object obj && !obj))
                return "A key is required.";

            bool rename = originalKey != null && !Equals(originalKey, Key);
            if (!delete && (originalKey == null || rename) && map != null && map.Contains(Key))
                return "This key already exists.";

            if (!delete && Root.Validate() is string error) return error;

            Undo.RegisterCompleteObjectUndo(owner, delete ? "Remove dictionary entry" : "Save dictionary entry");
            if (map == null)
            {
                map = (IDictionary)Activator.CreateInstance(field.FieldType);
                field.SetValue(owner, map);
            }

            if (delete)
                map.Remove(originalKey);
            else
            {
                Root.Commit();
                map[Key] = Value;
                if (rename) map.Remove(originalKey);
            }

            EditorUtility.SetDirty(owner);
            return null;
        }
    }
}

