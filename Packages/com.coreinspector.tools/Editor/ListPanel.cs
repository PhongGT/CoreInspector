using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    internal sealed class ListPanel
    {
        private readonly ListDrawerSettingsAttribute settings;
        private bool expanded;
        private int page;

        internal ListPanel(ListDrawerSettingsAttribute settings)
        {
            this.settings = settings;
            expanded = settings.Expanded;
        }

        internal static (int start, int end, int pages) Range(int count, int page, int size)
        {
            size = Mathf.Max(1, size);
            int pages = Mathf.Max(1, 1 + (count - 1) / size);
            int start = Mathf.Clamp(page, 0, pages - 1) * size;
            return (start, start + Mathf.Min(size, count - start), pages);
        }

        internal static int Navigation(int page, int pages)
        {
            page = Mathf.Min(page, pages - 1);
            if (pages > 1)
            {
                using var nav = new EditorGUILayout.HorizontalScope();
                if (GUILayout.Button("‹")) page = Mathf.Max(0, page - 1);
                GUILayout.Label($"{page + 1} / {pages}", EditorStyles.centeredGreyMiniLabel);
                if (GUILayout.Button("›")) page = Mathf.Min(pages - 1, page + 1);
            }

            return page;
        }

        internal void Draw(SerializedProperty property)
        {
            using var panel = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            int count = property.arraySize;
            string label = property.displayName + (settings.ShowItemCount ? $" ({count})" : "");
            expanded = EditorGUILayout.Foldout(expanded, label, true);
            if (!expanded) return;
            int size = settings.ShowPaging ? settings.NumberOfItemsPerPage : count;
            var (start, end, pages) = Range(count, page, size);
            page = Navigation(page, pages);
            using var disabled = new EditorGUI.DisabledScope(settings.IsReadOnly || !property.editable);
            int from = -1, to = -1, remove = -1;
            for (int i = start; i < end; i++)
            {
                using var item = new EditorGUILayout.HorizontalScope();
                if (settings.DraggableItems)
                {
                    int drag = ListHandle.Draw(this, i);
                    if (drag >= 0) (from, to) = (drag, i);
                }
                EditorGUILayout.PropertyField(property.GetArrayElementAtIndex(i), GUIContent.none, true);
                if (settings.DraggableItems)
                {
                    using (new EditorGUI.DisabledScope(i == 0))
                        if (GUILayout.Button("↑", GUILayout.Width(24))) (from, to) = (i, i - 1);
                    using (new EditorGUI.DisabledScope(i == count - 1))
                        if (GUILayout.Button("↓", GUILayout.Width(24))) (from, to) = (i, i + 1);
                }
                if (!settings.HideRemoveButton && GUILayout.Button("−", GUILayout.Width(24))) remove = i;
            }

            if (!settings.HideAddButton && GUILayout.Button("+ Add element"))
            {
                property.arraySize++;
                page = Range(count + 1, int.MaxValue, settings.ShowPaging ? size : count + 1).pages - 1;
            }
            else if (remove >= 0) Delete(property, remove);
            else if (from >= 0 && from < count) property.MoveArrayElement(from, to);
        }

        internal static void Delete(SerializedProperty property, int index)
        {
            int count = property.arraySize;
            property.DeleteArrayElementAtIndex(index);
            if (count == property.arraySize) property.DeleteArrayElementAtIndex(index);
        }
    }
}

