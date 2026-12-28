using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    internal sealed class NestedFieldDrawer
    {
        private readonly NestedInput input = new();
        private NestedDraft draft;
        private string error;

        internal void Draw(Object owner, FieldInfo field, string label)
        {
            var value = field.GetValue(owner);
            bool locked = DictionaryEdit.Locked(owner, field);
            using var panel = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label, OdinFields.Describe(value));
                using (new EditorGUI.DisabledScope(locked))
                    if (draft == null && GUILayout.Button("Edit", GUILayout.Width(46)))
                    {
                        draft = new NestedDraft(field.FieldType, value) { Expanded = true };
                        draft.Configure(field);
                    }
            }

            if (draft == null) return;
            using (new EditorGUI.DisabledScope(locked))
            {
                input.Draw(draft, !EditorUtility.IsPersistent(owner));
                if (GUILayout.Button("Save"))
                {
                    error = ReferenceEquals(draft.Original, field.GetValue(owner))
                        ? draft.Validate() : "Field changed. Cancel and reopen it.";
                    if (error == null)
                    {
                        Undo.RegisterCompleteObjectUndo(owner, "Edit " + label);
                        draft.Commit();
                        if (!ReferenceEquals(draft.Original, draft.Value)) field.SetValue(owner, draft.Value);
                        EditorUtility.SetDirty(owner);
                        draft = null;
                    }
                }
            }
            if (GUILayout.Button("Cancel"))
            {
                draft = null;
                error = null;
            }
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
        }
    }
}

