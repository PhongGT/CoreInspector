using System;
using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    [CustomPropertyDrawer(typeof(ConditionAttribute), true)]
    public sealed class ConditionDrawer : PropertyDrawer
    {
        private const float ErrorHeight = 54f;
        internal enum State { Hidden, Disabled, Visible }

        internal static State Resolve(ConditionAttribute rule, UnityEngine.Object[] targets)
        {
            bool any = false;
            bool all = true;
            foreach (var target in targets)
            {
                bool value = ExpressionResolver.EvaluateCondition(target, rule.Condition);
                if (rule is HideIfAttribute or DisableIfAttribute)
                    value = !value;

                any |= value;
                all &= value;
            }

            if (!any && rule is ShowIfAttribute or HideIfAttribute)
                return State.Hidden;

            return all ? State.Visible : State.Disabled;
        }

        private State Evaluate(SerializedProperty property, out string error)
        {
            error = null;
            try
            {
                return Resolve((ConditionAttribute)attribute, property.serializedObject.targetObjects);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException
                or FormatException or ArithmeticException or NullReferenceException
                or MissingReferenceException or System.Reflection.AmbiguousMatchException)
            {
                error = exception.Message;
                return State.Visible;
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (Evaluate(property, out var error) == State.Hidden)
                return -EditorGUIUtility.standardVerticalSpacing;

            return EditorGUI.GetPropertyHeight(property, label, true) + (error == null ? 0 : ErrorHeight);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var state = Evaluate(property, out var error);
            if (state == State.Hidden)
                return;

            if (error != null)
            {
                EditorGUI.HelpBox(new Rect(position.x, position.y, position.width, ErrorHeight),
                    error, MessageType.Error);
                position.yMin += ErrorHeight;
            }

            using (new EditorGUI.DisabledScope(state == State.Disabled))
                EditorGUI.PropertyField(position, property, label, true);
        }
    }
}
