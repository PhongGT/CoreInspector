using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CoreInspector
{
    [CustomPropertyDrawer(typeof(ValueDropdownAttribute))]
    public sealed class DropdownDrawer : PropertyDrawer
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        internal static IEnumerable Options(object owner, string name)
        {
            object result = null;
            bool found = false;
            for (var type = owner.GetType(); type != null && !found; type = type.BaseType)
            {
                if (type.GetField(name, Flags) is FieldInfo field)
                    result = field.GetValue(owner);
                else if (type.GetProperty(name, Flags) is PropertyInfo property)
                    result = property.GetValue(owner);
                else if (type.GetMethod(name, Flags, null, Type.EmptyTypes, null) is MethodInfo method &&
                         !method.ContainsGenericParameters)
                    result = method.Invoke(owner, null);
                else continue;
                found = true;
            }

            if (!found && name.StartsWith("@")) result = ExpressionResolver.Evaluate(owner, name);
            if (result is string || result is not IEnumerable options)
                throw new ArgumentException($"Expected an enumerable source: {name}");
            return options;
        }

        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            using var scope = new EditorGUI.PropertyScope(rect, label, property);
            var owner = property.serializedObject.targetObject;
            var source = ((ValueDropdownAttribute)attribute).Source;
            var values = new List<object>();
            var names = new List<string>();
            try
            {
                foreach (var item in Options(owner, source))
                {
                    if (item == null ? fieldInfo.FieldType.IsValueType : !fieldInfo.FieldType.IsInstanceOfType(item))
                        throw new ArgumentException($"Expected {fieldInfo.FieldType.Name} values.");
                    values.Add(item);
                    names.Add(item is Object obj && obj ? obj.name : item?.ToString() ?? "(null)");
                }
            }
            catch (Exception ex) when (ex is ArgumentException or TargetInvocationException or InvalidOperationException)
            {
                EditorGUI.HelpBox(rect, ex.GetBaseException().Message, MessageType.Error);
                return;
            }

            if (values.Count == 0)
            {
                EditorGUI.LabelField(rect, scope.content, new GUIContent("No options"));
                return;
            }
            bool enumeration = property.propertyType == SerializedPropertyType.Enum;
            object current = enumeration ? Enum.ToObject(fieldInfo.FieldType, property.intValue) : property.boxedValue;
            int index = property.hasMultipleDifferentValues ? -1 : values.IndexOf(current);
            int next = EditorGUI.Popup(rect, scope.content.text, index, names.ToArray());
            if (next < 0 || next == index) return;
            if (enumeration) property.intValue = Convert.ToInt32(values[next]);
            else property.boxedValue = values[next];
        }
    }
}
