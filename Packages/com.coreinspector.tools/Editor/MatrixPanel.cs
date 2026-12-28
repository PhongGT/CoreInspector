using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CoreInspector
{
    internal sealed class MatrixPanel
    {
        private const int PageSize = 8;
        private int rowPage;
        private int columnPage;
        private Vector2 scroll;
        private bool expanded = true;

        internal static Array Resize(Array original, Type element, int rows, int columns)
        {
            if (rows < 0 || columns < 0 || (long)rows * columns > 65536)
                throw new ArgumentOutOfRangeException(nameof(rows));
            var result = Array.CreateInstance(element, rows, columns);
            if (original == null) return result;
            for (int r = 0; r < Math.Min(rows, original.GetLength(0)); r++)
                for (int c = 0; c < Math.Min(columns, original.GetLength(1)); c++)
                    result.SetValue(original.GetValue(r, c), r, c);
            return result;
        }

        internal void Draw(Object owner, FieldInfo field)
        {
            var options = field.GetCustomAttribute<TableMatrixAttribute>();
            var element = field.FieldType.GetElementType();
            if (element == null || field.FieldType.GetArrayRank() != 2 || !DictionaryInput.Supports(element))
            {
                EditorGUILayout.HelpBox("TableMatrix expects a supported T[,] field.", MessageType.Warning);
                return;
            }

            var matrix = (Array)field.GetValue(owner);
            int rows = matrix?.GetLength(0) ?? 0, cols = matrix?.GetLength(1) ?? 0;
            bool locked = options.IsReadOnly || DictionaryEdit.Locked(owner, field);
            using var box = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            expanded = EditorGUILayout.Foldout(expanded,
                $"{ObjectNames.NicifyVariableName(field.Name)} [{rows} × {cols}]", true);
            if (!expanded) return;
            if (!locked && (options.Resizable || matrix == null))
            {
                int height = Mathf.Clamp(EditorGUILayout.DelayedIntField("Rows", rows), 0, 256);
                int width = Mathf.Clamp(EditorGUILayout.DelayedIntField("Columns", cols), 0, 256);
                if (matrix == null && GUILayout.Button("Create 3 × 3")) height = width = 3;
                if ((height != rows || width != cols) && rows <= 256 && cols <= 256)
                {
                    Undo.RegisterCompleteObjectUndo(owner, "Resize matrix");
                    field.SetValue(owner, Resize(matrix, element, height, width));
                    EditorUtility.SetDirty(owner);
                    return;
                }
            }
            if (matrix == null || rows == 0 || cols == 0) return;
            var y = ListPanel.Range(rows, rowPage, PageSize);
            var x = ListPanel.Range(cols, columnPage, PageSize);
            if (y.pages > 1) GUILayout.Label("Rows");
            rowPage = ListPanel.Navigation(rowPage, y.pages);
            if (x.pages > 1) GUILayout.Label("Columns");
            columnPage = ListPanel.Navigation(columnPage, x.pages);
            using var view = new EditorGUILayout.ScrollViewScope(scroll, GUILayout.ExpandHeight(false));
            scroll = view.scrollPosition;
            using var disabled = new EditorGUI.DisabledScope(locked);
            for (int row = y.start; row < y.end; row++)
            {
                using var line = new EditorGUILayout.HorizontalScope();
                GUILayout.Label(row.ToString(), GUILayout.Width(28));
                for (int col = x.start; col < x.end; col++)
                {
                    using var cell = new EditorGUILayout.VerticalScope(GUILayout.Width(94));
                    if (row == y.start) GUILayout.Label($"[{col}]", EditorStyles.centeredGreyMiniLabel);
                    EditorGUI.BeginChangeCheck();
                    object next = DictionaryInput.Draw(element, matrix.GetValue(row, col), !EditorUtility.IsPersistent(owner));
                    if (!EditorGUI.EndChangeCheck()) continue;
                    Undo.RegisterCompleteObjectUndo(owner, "Edit matrix");
                    matrix.SetValue(next, row, col);
                    EditorUtility.SetDirty(owner);
                }
            }
        }
    }
}
