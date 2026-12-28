using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CoreInspector
{
    [CustomPropertyDrawer(typeof(PreviewFieldAttribute))]
    public sealed class PreviewDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            ((PreviewFieldAttribute)attribute).Height;

        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference)
            {
                EditorGUI.HelpBox(rect, "PreviewField requires an object reference.", MessageType.Warning);
                return;
            }

            using var scope = new EditorGUI.PropertyScope(rect, label, property);
            float side = Mathf.Min(rect.height, rect.width / 3);
            var preview = new Rect(rect.xMax - side, rect.y, side, side);
            rect.xMax = preview.x - 4;
            rect.height = EditorGUIUtility.singleLineHeight;
            EditorGUI.PropertyField(rect, property, scope.content);
            var obj = property.objectReferenceValue;
            if (!obj || property.hasMultipleDifferentValues) return;
            var image = AssetPreview.GetAssetPreview(obj) ?? AssetPreview.GetMiniThumbnail(obj);
            if (image) GUI.DrawTexture(preview, image, ScaleMode.ScaleToFit);
            if (GUI.Button(preview, GUIContent.none, GUIStyle.none)) EditorGUIUtility.PingObject(obj);
        }
    }

    internal sealed class InlinePanel : IDisposable
    {
        private static readonly HashSet<Object> Ancestors = new();
        private Editor editor;
        private bool expanded;

        internal InlinePanel(bool expanded) => this.expanded = expanded;

        internal void Draw(Object owner, Object reference)
        {
            if (editor && editor.target != reference) Dispose();
            if (!reference) return;
            if (reference == owner || Ancestors.Contains(reference) || Ancestors.Count >= 8)
            {
                EditorGUILayout.HelpBox("Recursive or deeply nested reference.", MessageType.Info);
                return;
            }

            expanded = EditorGUILayout.Foldout(expanded, reference.name, true);
            if (!expanded) return;
            Editor.CreateCachedEditor(reference, null, ref editor);
            if (!editor) return;

            Ancestors.Add(owner);
            try
            {
                using var panel = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
                using var disabled = new EditorGUI.DisabledScope((reference.hideFlags & HideFlags.NotEditable) != 0);
                editor.OnInspectorGUI();
            }
            finally
            {
                Ancestors.Remove(owner);
            }
        }

        public void Dispose()
        {
            if (editor) Object.DestroyImmediate(editor);
            editor = null;
        }
    }
}
