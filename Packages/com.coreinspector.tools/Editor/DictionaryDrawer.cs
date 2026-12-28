using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CoreInspector
{
    internal sealed class DictionaryDrawer
    {
        private const int PageSize = 20;
        private readonly FieldInfo field;
        private readonly Type[] types;
        private int page;
        private bool expanded = true;
        private readonly NestedInput input = new();
        private DictionaryEdit draft;
        private string error;

        internal DictionaryDrawer(FieldInfo field)
        {
            this.field = field;
            types = field.FieldType.GetGenericArguments();
        }

        internal void Draw(Object owner, string label, IDictionary map)
        {
            int count = map?.Count ?? 0;
            using var panel = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            expanded = EditorGUILayout.Foldout(expanded, $"{label} ({count})", true);
            if (!expanded) return;

            bool locked = DictionaryEdit.Locked(owner, field);
            bool supported = DictionaryInput.Supports(types[0]) && NestedDraft.Supports(types[1]);
            if (PrefabUtility.IsPartOfPrefabInstance(owner))
                EditorGUILayout.HelpBox("Open the source prefab to edit this dictionary.", MessageType.Info);
            else if (!supported)
                EditorGUILayout.HelpBox("Unsupported entry type. Removal only.", MessageType.Info);

            using (new EditorGUI.DisabledScope(locked))
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Key", EditorStyles.miniBoldLabel);
                GUILayout.Label("Value", EditorStyles.miniBoldLabel);
                using (new EditorGUI.DisabledScope(!supported || draft != null))
                    if (GUILayout.Button("+ Add", GUILayout.Width(76)))
                        draft = new DictionaryEdit(map, types);
            }

            int pages = Math.Max(1, (count + PageSize - 1) / PageSize);
            page = Math.Min(page, pages - 1);
            if (map != null)
                using (new EditorGUI.DisabledScope(locked))
                    Rows(map, owner, supported);
            if (pages > 1) Pagination(pages);
            if (draft != null && !locked) Edit(owner);
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
        }

        private void Rows(IDictionary map, Object owner, bool supported)
        {
            int index = 0;
            DictionaryEdit removal = null;
            using var disabled = new EditorGUI.DisabledScope(draft != null);
            foreach (DictionaryEntry entry in map)
            {
                if (index++ < page * PageSize) continue;
                if (index > (page + 1) * PageSize) break;
                using var row = new EditorGUILayout.HorizontalScope();
                GUILayout.Label(OdinFields.Describe(entry.Key), EditorStyles.textField, GUILayout.MinWidth(20));
                GUILayout.Label(OdinFields.Describe(entry.Value), EditorStyles.textField, GUILayout.MinWidth(20));
                using (new EditorGUI.DisabledScope(!supported))
                    if (GUILayout.Button("Edit", GUILayout.Width(46)))
                        draft = new DictionaryEdit(map, types, entry.Key);
                if (GUILayout.Button("−", GUILayout.Width(26)))
                    removal = new DictionaryEdit(map, types, entry.Key);
            }
            if (removal != null)
                error = removal.Apply(owner, field, true);
        }

        private void Pagination(int pages)
        {
            using var row = new EditorGUILayout.HorizontalScope();
            if (GUILayout.Button("‹")) page = Math.Max(0, page - 1);
            GUILayout.Label($"{page + 1} / {pages}", EditorStyles.centeredGreyMiniLabel);
            if (GUILayout.Button("›")) page = Math.Min(pages - 1, page + 1);
        }

        private void Edit(Object owner)
        {
            bool scene = !EditorUtility.IsPersistent(owner);
            GUILayout.Label($"Key ({types[0].Name})", EditorStyles.miniBoldLabel);
            draft.Key = DictionaryInput.Draw(types[0], draft.Key, scene);
            GUILayout.Label($"Value ({types[1].Name})", EditorStyles.miniBoldLabel);
            input.Draw(draft.Root, scene);
            using var row = new EditorGUILayout.HorizontalScope();
            if (GUILayout.Button("Save"))
            {
                error = draft.Apply(owner, field);
                if (error == null) draft = null;
            }
            if (GUILayout.Button("Cancel"))
            {
                draft = null;
                error = null;
            }
        }
    }
}


