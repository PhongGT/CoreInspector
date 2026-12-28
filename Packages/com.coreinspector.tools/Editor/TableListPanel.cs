using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    internal sealed class TableListPanel
    {
        private readonly TableListAttribute settings;
        private int page;
        private Vector2 scroll;
        private bool expanded = true;

        internal TableListPanel(TableListAttribute settings) => this.settings = settings;

        internal static List<string> Columns(SerializedProperty row)
        {
            var names = new List<string>();
            if (row.propertyType != SerializedPropertyType.Generic || row.isArray) return names;
            using var child = row.Copy();
            if (!child.NextVisible(true)) return names;
            while (child.depth == row.depth + 1)
            {
                names.Add(child.name);
                if (!child.NextVisible(false)) break;
            }
            return names;
        }

        internal void Draw(SerializedProperty list)
        {
            using var box = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            int count = list.arraySize;
            expanded = EditorGUILayout.Foldout(expanded, $"{list.displayName} ({count})", true);
            if (!expanded) return;
            int size = Mathf.Max(1, settings.NumberOfItemsPerPage);
            var (start, end, pages) = ListPanel.Range(count, page, size);
            page = ListPanel.Navigation(page, pages);
            using var disabled = new EditorGUI.DisabledScope(settings.IsReadOnly || !list.editable);
            if (count > 0) DrawRows(list, start, end);
            if (GUILayout.Button("+ Add row"))
            {
                page = list.arraySize / size;
                list.arraySize++;
            }
        }

        private void DrawRows(SerializedProperty list, int start, int end)
        {
            using var first = list.GetArrayElementAtIndex(start);
            var names = Columns(first);
            float width = Mathf.Max(110, (EditorGUIUtility.currentViewWidth - 135) / Mathf.Max(1, names.Count));
            using var view = new EditorGUILayout.ScrollViewScope(scroll, false, false,
                GUILayout.MaxHeight(350), GUILayout.ExpandHeight(false));
            scroll = view.scrollPosition;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("#", GUILayout.Width(32));
                if (names.Count == 0) GUILayout.Label("Value", GUILayout.Width(width));
                foreach (string name in names)
                    GUILayout.Label(ObjectNames.NicifyVariableName(name), GUILayout.Width(width));
            }

            int remove = -1, from = -1, to = -1;
            for (int i = start; i < end; i++)
            {
                using var row = new EditorGUILayout.HorizontalScope();
                GUILayout.Label(i.ToString(), GUILayout.Width(32));
                using var element = list.GetArrayElementAtIndex(i);
                if (names.Count == 0) Cell(element, width);
                foreach (string name in names)
                {
                    using var cell = element.FindPropertyRelative(name);
                    Cell(cell, width);
                }
                using (new EditorGUI.DisabledScope(i == 0))
                    if (GUILayout.Button("↑", GUILayout.Width(22))) (from, to) = (i, i - 1);
                using (new EditorGUI.DisabledScope(i == list.arraySize - 1))
                    if (GUILayout.Button("↓", GUILayout.Width(22))) (from, to) = (i, i + 1);
                if (GUILayout.Button("−", GUILayout.Width(22))) remove = i;
            }
            if (remove >= 0) ListPanel.Delete(list, remove);
            else if (from >= 0) list.MoveArrayElement(from, to);
        }

        private static void Cell(SerializedProperty property, float width)
        {
            using var cell = new EditorGUILayout.VerticalScope(GUILayout.Width(width));
            EditorGUILayout.PropertyField(property, GUIContent.none, true);
        }
    }
}
