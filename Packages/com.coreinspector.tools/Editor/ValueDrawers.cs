using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    [CustomPropertyDrawer(typeof(ProgressBarAttribute))]
    public sealed class ProgressBarDrawer : PropertyDrawer
    {
        internal static float Fraction(float value, ProgressBarAttribute range) =>
            Mathf.InverseLerp(range.Min, range.Max, value);

        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            var range = (ProgressBarAttribute)attribute;
            if (range.Max <= range.Min || property.propertyType is not
                (SerializedPropertyType.Integer or SerializedPropertyType.Float))
            {
                EditorGUI.HelpBox(rect, "Expected a number and min < max.", MessageType.Error);
                return;
            }

            using var scope = new EditorGUI.PropertyScope(rect, label, property);
            var bar = EditorGUI.PrefixLabel(rect, scope.content);
            bool integer = property.propertyType == SerializedPropertyType.Integer;
            float value = integer ? property.intValue : property.floatValue;
            bool mixed = property.hasMultipleDifferentValues;
            var fill = bar;
            fill.width *= mixed ? 0 : Fraction(value, range);
            EditorGUI.DrawRect(bar, new Color(.18f, .18f, .18f));
            if (range.ColorName == null || !ColorUtility.TryParseHtmlString(range.ColorName, out var color))
                color = new Color(.12f, .47f, .75f);
            EditorGUI.DrawRect(fill, color * GUI.color);
            GUI.Label(bar, mixed ? "—" : $"{value:0.##} / {range.Max:0.##}", EditorStyles.whiteBoldLabel);

            var evt = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive, bar);
            var action = evt.GetTypeForControl(id);
            if (action == EventType.MouseUp && GUIUtility.hotControl == id)
            {
                GUIUtility.hotControl = 0;
                evt.Use();
                return;
            }
            if (!GUI.enabled || evt.button != 0 || bar.width <= 0)
                return;

            if (action == EventType.MouseDown && bar.Contains(evt.mousePosition))
                GUIUtility.hotControl = id;
            else if (action != EventType.MouseDrag || GUIUtility.hotControl != id)
                return;

            float next = Mathf.Lerp(range.Min, range.Max, (evt.mousePosition.x - bar.x) / bar.width);
            if (integer)
                property.intValue = Mathf.RoundToInt(next);
            else
                property.floatValue = next;
            GUI.changed = true;
            evt.Use();
        }
    }

    [CustomPropertyDrawer(typeof(EnumToggleButtonsAttribute))]
    public sealed class EnumToggleDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.Enum)
            {
                EditorGUI.HelpBox(rect, "Expected an enum.", MessageType.Error);
                return;
            }

            using var scope = new EditorGUI.PropertyScope(rect, label, property);
            var buttons = EditorGUI.PrefixLabel(rect, scope.content);
            int index = property.hasMultipleDifferentValues ? -1 : property.enumValueIndex;
            int next = GUI.Toolbar(buttons, index, property.enumDisplayNames);
            if (next >= 0 && next != index)
                property.enumValueIndex = next;
        }
    }
}

