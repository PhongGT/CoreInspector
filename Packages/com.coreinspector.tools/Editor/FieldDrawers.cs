using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    [CustomPropertyDrawer(typeof(TitleAttribute))]
    public sealed class TitleDrawer : DecoratorDrawer
    {
        public override float GetHeight() => EditorGUIUtility.singleLineHeight + 8;
        public override void OnGUI(Rect rect)
        {
            rect.yMin += 5;
            EditorGUI.LabelField(rect, ((TitleAttribute)attribute).Text, EditorStyles.boldLabel);
        }
    }

    [CustomPropertyDrawer(typeof(InfoBoxAttribute))]
    public sealed class InfoBoxDrawer : DecoratorDrawer
    {
        private string Text => ((InfoBoxAttribute)attribute).Text;
        public override float GetHeight() => Mathf.Max(40,
            EditorStyles.helpBox.CalcHeight(new GUIContent(Text), Mathf.Max(80, EditorGUIUtility.currentViewWidth - 96)) + 8);
        public override void OnGUI(Rect rect) => EditorGUI.HelpBox(rect, Text, MessageType.Info);
    }

    [CustomPropertyDrawer(typeof(ReadOnlyAttribute))]
    [CustomPropertyDrawer(typeof(GUIColorAttribute))]
    [CustomPropertyDrawer(typeof(RequiredAttribute))]
    public sealed class FieldDrawer : PropertyDrawer
    {
        private const float WarningHeight = 40;

        internal static bool Missing(SerializedProperty property)
        {
            if (property.hasMultipleDifferentValues)
            {
                foreach (var target in property.serializedObject.targetObjects)
                {
                    using var single = new SerializedObject(target);
                    var item = single.FindProperty(property.propertyPath);
                    if (item == null || Missing(item))
                        return true;
                }
                return false;
            }

            return property.propertyType switch
            {
                SerializedPropertyType.String => string.IsNullOrWhiteSpace(property.stringValue),
                SerializedPropertyType.ObjectReference => !property.objectReferenceValue,
                SerializedPropertyType.ManagedReference => property.managedReferenceValue == null,
                _ => property.isArray && property.arraySize == 0
            };
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float extra = attribute is RequiredAttribute && Missing(property) ? WarningHeight : 0;
            return EditorGUI.GetPropertyHeight(property, label, true) + extra;
        }

        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            if (attribute is RequiredAttribute required && Missing(property))
            {
                var box = new Rect(rect.x, rect.y, rect.width, WarningHeight);
                EditorGUI.HelpBox(box, required.Message ?? $"{property.displayName} is required.", MessageType.Error);
                rect.yMin += WarningHeight;
            }

            var previous = GUI.color;
            try
            {
                if (attribute is GUIColorAttribute tint)
                    GUI.color *= tint.Color;
                using (new EditorGUI.DisabledScope(attribute is ReadOnlyAttribute))
                    EditorGUI.PropertyField(rect, property, label, true);
            }
            finally
            {
                GUI.color = previous;
            }
        }
    }
}
