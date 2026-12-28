using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using OdinSerializer;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CoreInspector
{
    // Keep live references intact until the outer row is validated and recorded for Undo.
    internal sealed class NestedDraft
    {
        internal readonly Type Type;
        internal readonly object Original;
        internal object Value { get; private set; }
        internal bool Expanded;
        internal ListDrawerSettingsAttribute Settings { get; private set; }
        internal int Page;
        internal bool Polymorphic { get; private set; }

        internal void Configure(FieldInfo field)
        {
            Polymorphic = field.IsDefined(typeof(PolymorphicAttribute));
            Settings = field.GetCustomAttribute<ListDrawerSettingsAttribute>();
            if (Settings != null) Expanded = Settings.Expanded;
        }
        internal readonly List<(FieldInfo field, NestedDraft node)> Fields = new();
        internal readonly List<(NestedDraft key, NestedDraft value)> Rows = new();
        internal ListDraft ListItems { get; private set; }
        private IDictionary snapshot;
        private bool opened;
        private bool structuralChange;

        internal NestedDraft(Type type, object value)
        {
            Type = type;
            Original = Value = value;
        }

        internal static bool IsMap(Type type) =>
            type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Dictionary<,>);

        internal static bool IsList(Type type) =>
            type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>);

        internal static bool Supports(Type type) => DictionaryInput.Supports(type) ||
            IsMap(type) || IsList(type) || ((type.IsClass || type.IsInterface) && !typeof(IEnumerable).IsAssignableFrom(type)
                && !typeof(Delegate).IsAssignableFrom(type));

        internal void Replace(object value)
        {
            Value = value;
            Fields.Clear();
            Rows.Clear();
            opened = structuralChange = false;
            snapshot = null;
            ListItems = null;
        }

        internal void Open()
        {
            if (opened || Value == null) return;
            opened = true;
            var type = Value.GetType();
            if (IsList(type))
            {
                ListItems = new ListDraft((IList)Value);
                return;
            }
            if (IsMap(type))
            {
                var args = type.GetGenericArguments();
                snapshot = NewMap(type);
                foreach (DictionaryEntry entry in (IDictionary)Value)
                {
                    snapshot.Add(entry.Key, entry.Value);
                    Rows.Add((new NestedDraft(args[0], entry.Key), new NestedDraft(args[1], entry.Value)));
                }
                return;
            }

            foreach (var member in FormatterUtilities.GetSerializableMembers(type, SerializationPolicies.Unity))
                if (member is FieldInfo field && !field.IsInitOnly && !field.IsDefined(typeof(HideInInspector))
                    && !field.IsDefined(typeof(ReadOnlyAttribute)))
                {
                    var child = new NestedDraft(field.FieldType, field.GetValue(Value));
                    child.Configure(field);
                    Fields.Add((field, child));
                }
        }

        private IDictionary NewMap(Type type) =>
            (IDictionary)Activator.CreateInstance(type, new[] { type.GetProperty("Comparer").GetValue(Value) });

        internal void Add()
        {
            var types = Value.GetType().GetGenericArguments();
            Rows.Add((Empty(types[0]), Empty(types[1])));
            structuralChange = true;
        }

        internal void Remove(int index)
        {
            Rows.RemoveAt(index);
            structuralChange = true;
        }

        internal static NestedDraft Empty(Type type) =>
            new NestedDraft(type, type.IsValueType ? Activator.CreateInstance(type) : type == typeof(string) ? "" : null);

        private bool Changed => !Same(Original, Value);
        internal static bool Same(object a, object b) =>
            ReferenceEquals(a, b) || (a != null && (a is string || a.GetType().IsValueType) && a.Equals(b));

        internal string Validate()
        {
            foreach (var (field, child) in Fields)
            {
                if (!Same(field.GetValue(Value), child.Original)) return "A field changed. Reopen the entry.";
                var error = child.Validate();
                if (error != null) return error;
            }

            if (ListItems != null) return ListItems.Validate();
            if (snapshot == null) return null;
            var map = (IDictionary)Value;
            if (map.Count != snapshot.Count) return "Dictionary changed. Reopen the entry.";
            foreach (DictionaryEntry item in snapshot)
                if (!map.Contains(item.Key) || !Same(map[item.Key], item.Value))
                    return "Dictionary changed. Reopen the entry.";

            var check = NewMap(Value.GetType());
            foreach (var (key, child) in Rows)
            {
                if (key.Value == null || key.Value is Object obj && !obj) return "A nested key is required.";
                if (check.Contains(key.Value)) return "Duplicate nested key.";
                check.Add(key.Value, child.Value);
                var error = child.Validate();
                if (error != null) return error;
            }
            return null;
        }

        internal void Commit()
        {
            foreach (var (field, child) in Fields)
            {
                child.Commit();
                if (child.Changed) field.SetValue(Value, child.Value);
            }

            ListItems?.Commit();
            if (snapshot == null) return;
            bool rebuild = structuralChange;
            foreach (var (key, child) in Rows)
            {
                child.Commit();
                rebuild |= key.Changed || child.Changed;
            }
            if (!rebuild) return;
            var map = (IDictionary)Value;
            map.Clear();
            foreach (var (key, child) in Rows)
                map.Add(key.Value, child.Value);
        }
    }
}



