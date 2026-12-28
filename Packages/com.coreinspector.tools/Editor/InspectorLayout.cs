using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;


namespace CoreInspector
{
    internal sealed class InspectorLayout : IDisposable
    {
        private readonly InspectorGroup root = new();
        private readonly Dictionary<string, InlinePanel> panels = new();
        private readonly Dictionary<string, ListPanel> lists = new();
        private readonly Dictionary<string, TableListPanel> tables = new();
        private readonly HashSet<string> polymorphic = new();
        private readonly SerializedObject data;
        private readonly OdinFields odin;
        private readonly HashSet<string> odinNames = new();
        internal bool Active { get; private set; }

        internal InspectorLayout(SerializedObject data, OdinFields odin)
        {
            this.data = data;
            this.odin = odin;
            var target = data.targetObject;
            using var property = data.GetIterator();
            bool enter = true;
            while (property.NextVisible(enter))
            {
                enter = false;
                Add(property.name, Find(target.GetType(), property.name));
            }
            if (data.isEditingMultipleObjects || target is not
                (OdinSerializer.SerializedMonoBehaviour or OdinSerializer.SerializedScriptableObject)) return;
            foreach (var field in OdinFields.Find(target.GetType()))
            {
                if (!field.IsDefined(typeof(GroupAttribute))) continue;
                odinNames.Add(field.Name);
                Add(field.Name, field);
            }
        }

        private static FieldInfo Find(Type type, string name)
        {
            for (; type != null; type = type.BaseType)
            {
                var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null) return field;
            }
            return null;
        }

        private void Add(string name, FieldInfo field)
        {
            root.Add(name, field);
            if (field == null) return;
            if (field.GetCustomAttribute<InlineEditorAttribute>() is { } inline)
                panels[name] = new InlinePanel(inline.Expanded);
            if (field.GetCustomAttribute<ListDrawerSettingsAttribute>() is { } settings)
                lists[name] = new ListPanel(settings);
            if (field.GetCustomAttribute<TableListAttribute>() is { } table)
                tables[name] = new TableListPanel(table);
            if (field.IsDefined(typeof(PolymorphicAttribute))) polymorphic.Add(name);
            Active |= tables.Count > 0 || polymorphic.Count > 0 || panels.Count > 0 || lists.Count > 0 || field.IsDefined(typeof(GroupAttribute));
        }

        internal void Draw()
        {
            data.UpdateIfRequiredOrScript();
            root.Draw(DrawField);
            data.ApplyModifiedProperties();
        }

        private void DrawField(InspectorGroup item)
        {
            if (odinNames.Contains(item.Name))
            {
                odin.DrawField(data.targetObject, item.Field);
                return;
            }
            using var property = data.FindProperty(item.Name);
            if (property == null) return;
            var state = ConditionDrawer.State.Visible;
            if ((panels.ContainsKey(item.Name) || lists.ContainsKey(item.Name) ||
                tables.ContainsKey(item.Name) || polymorphic.Contains(item.Name)) &&
                item.Field?.GetCustomAttribute<ConditionAttribute>() is { } rule)
            {
                try { state = ConditionDrawer.Resolve(rule, data.targetObjects); }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or
                    NullReferenceException or ArithmeticException or FormatException or MissingReferenceException)
                {
                    EditorGUILayout.HelpBox(ex.Message, MessageType.Error);
                    return;
                }
                if (state == ConditionDrawer.State.Hidden) return;
            }

            using var disabled = new EditorGUI.DisabledScope(state == ConditionDrawer.State.Disabled ||
                item.Name == "m_Script" ||
                (data.isEditingMultipleObjects && (lists.ContainsKey(item.Name) || tables.ContainsKey(item.Name))) ||
                item.Field?.IsDefined(typeof(ReadOnlyAttribute)) == true);
            if (tables.TryGetValue(item.Name, out var table) && property.isArray &&
                property.propertyType != SerializedPropertyType.String && !data.isEditingMultipleObjects)
                table.Draw(property);
            else if (polymorphic.Contains(item.Name) && !data.isEditingMultipleObjects &&
                property.propertyType == SerializedPropertyType.ManagedReference)
                TypePicker.DrawReference(item.Field, property);
            else if (lists.TryGetValue(item.Name, out var list) && property.isArray &&
                property.propertyType != SerializedPropertyType.String && !data.isEditingMultipleObjects)
                list.Draw(property);
            else
                EditorGUILayout.PropertyField(property, true);

            if (panels.TryGetValue(item.Name, out var panel) && !data.isEditingMultipleObjects &&
                property.propertyType == SerializedPropertyType.ObjectReference)
                panel.Draw(data.targetObject, property.objectReferenceValue);
        }

        public void Dispose()
        {
            foreach (var panel in panels.Values) panel.Dispose();
        }
    }
}




