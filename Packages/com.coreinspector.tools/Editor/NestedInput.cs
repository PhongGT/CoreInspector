using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CoreInspector
{
    internal sealed class NestedInput
    {

        private readonly List<object> visited = new();

        internal void Draw(NestedDraft root, bool scene)
        {
            visited.Clear();
            DrawNode(root, scene, 0);
        }

        private void DrawNode(NestedDraft node, bool scene, int depth)
        {
            if (DictionaryInput.Supports(node.Type))
            {
                EditorGUI.BeginChangeCheck();
                var next = DictionaryInput.Draw(node.Type, node.Value, scene);
                if (EditorGUI.EndChangeCheck()) node.Replace(next);
                return;
            }

            if (!NestedDraft.Supports(node.Type) || depth >= 12 || node.Value is Object)
            {
                EditorGUILayout.LabelField(OdinFields.Describe(node.Value) + " (read-only)");
                return;
            }

            using var panel = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            bool locked = node.Settings?.IsReadOnly == true;
            if (node.Value == null)
            {
                using var creation = new EditorGUI.DisabledScope(locked);
                Create(node);
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                node.Expanded = EditorGUILayout.Foldout(node.Expanded, Caption(node), true);
                if (!locked && GUILayout.Button("Set null", GUILayout.Width(65)))
                {
                    node.Replace(null);
                    return;
                }
            }
            if (!node.Expanded) return;
            if (!locked && (node.Type.IsAbstract || node.Type.IsInterface || node.Polymorphic))
                PickType(node);
            if (visited.Exists(item => ReferenceEquals(item, node.Value)))
            {
                EditorGUILayout.LabelField("Shared reference — edit the first occurrence.");
                return;
            }
            visited.Add(node.Value);
            node.Open();
            if (node.ListItems != null)
                DrawList(node, scene, depth);
            else if (NestedDraft.IsMap(node.Value.GetType()))
                DrawMap(node, scene, depth);
            else
            {
                foreach (var (field, child) in node.Fields)
                {
                    GUILayout.Label(ObjectNames.NicifyVariableName(field.Name), EditorStyles.miniBoldLabel);
                    DrawNode(child, scene, depth + 1);
                }
                if (node.Fields.Count == 0) GUILayout.Label("No editable fields");
            }
        }

        private static string Caption(NestedDraft node)
        {
            var type = node.Value.GetType();
            if (!NestedDraft.IsList(type)) return type.Name;
            int count = node.ListItems?.Count ?? ((System.Collections.IList)node.Value).Count;
            string title = $"List<{type.GetGenericArguments()[0].Name}>";
            return node.Settings?.ShowItemCount == false ? title : $"{title} ({count})";
        }

        private void DrawList(NestedDraft node, bool scene, int depth)
        {
            var list = node.ListItems;
            var settings = node.Settings;
            int size = settings?.ShowPaging == true ? settings.NumberOfItemsPerPage : list.Count;
            var (start, end, pages) = ListPanel.Range(list.Count, node.Page, size);
            node.Page = ListPanel.Navigation(node.Page, pages);
            using var disabled = new EditorGUI.DisabledScope(settings?.IsReadOnly == true);
            int from = -1, to = -1, remove = -1;
            for (int i = start; i < end; i++)
            {
                using var panel = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(settings?.DraggableItems == false))
                    {
                        int dragged = ListHandle.Draw(list, i);
                        if (dragged >= 0) (from, to) = (dragged, i);
                        GUILayout.FlexibleSpace();
                        using (new EditorGUI.DisabledScope(i == 0))
                            if (GUILayout.Button("↑", GUILayout.Width(26))) (from, to) = (i, i - 1);
                        using (new EditorGUI.DisabledScope(i == list.Count - 1))
                            if (GUILayout.Button("↓", GUILayout.Width(26))) (from, to) = (i, i + 1);
                    }
                    if (settings?.HideRemoveButton != true && GUILayout.Button("−", GUILayout.Width(26))) remove = i;
                }
                DrawNode(list[i], scene, depth + 1);
            }

            bool add = settings?.HideAddButton != true && GUILayout.Button("+ Add element");
            if (!add && remove < 0 && from < 0) return;
            GUI.FocusControl(null);
            if (add)
            {
                list.Add();
                if (settings?.ShowPaging == true) node.Page = ListPanel.Range(list.Count, 0, size).pages - 1;
            }
            else if (remove >= 0) list.Remove(remove);
            else list.Move(from, to);
            GUI.changed = true;
        }

        private static void Create(NestedDraft node)
        {
            var type = node.Type;
            if (NestedDraft.IsMap(type) || (!node.Polymorphic && CanCreate(type)))
            {
                if (GUILayout.Button(NestedDraft.IsList(type) ? "Create list" : "Create " + type.Name))
                {
                    node.Replace(Activator.CreateInstance(type, true));
                    node.Expanded = true;
                }
                return;
            }

            PickType(node);
        }

        private static void PickType(NestedDraft node)
        {
            TypePicker.Draw(node.Type, node.Value?.GetType(), false, value =>
            {
                node.Replace(value);
                node.Expanded = true;
            });
        }

        private static bool CanCreate(Type type) =>
            type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters && type != typeof(object)
            && !typeof(Object).IsAssignableFrom(type) && NestedDraft.Supports(type)
            && type.GetConstructor(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null) != null;

        private void DrawMap(NestedDraft node, bool scene, int depth)
        {
            if (!DictionaryInput.Supports(node.Value.GetType().GetGenericArguments()[0]))
            {
                GUILayout.Label("Unsupported key type");
                return;
            }

            int remove = -1;
            for (int i = 0; i < node.Rows.Count; i++)
            {
                var (key, value) = node.Rows[i];
                using var row = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("Key", GUILayout.Width(30));
                    DrawNode(key, scene, depth + 1);
                    if (GUILayout.Button("−", GUILayout.Width(24))) remove = i;
                }
                GUILayout.Label("Value", EditorStyles.miniBoldLabel);
                DrawNode(value, scene, depth + 1);
            }
            if (remove >= 0) node.Remove(remove);
            if (GUILayout.Button("+ Add entry")) node.Add();
        }
    }
}




