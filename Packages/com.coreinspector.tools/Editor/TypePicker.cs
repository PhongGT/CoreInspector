using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CoreInspector
{
    internal static class TypePicker
    {
        private static readonly Dictionary<(Type, bool), Type[]> Cache = new();

        internal static Type[] Choices(Type contract, bool unity)
        {
            if (Cache.TryGetValue((contract, unity), out var result)) return result;
            var types = TypeCache.GetTypesDerivedFrom(contract).AsEnumerable().Append(contract);
            return Cache[(contract, unity)] = types.Where(t => t.IsClass && !t.IsAbstract &&
                !t.ContainsGenericParameters && t != typeof(object) && !typeof(Object).IsAssignableFrom(t)
                && !typeof(IEnumerable).IsAssignableFrom(t) && !typeof(Delegate).IsAssignableFrom(t)
                && (!unity || t.IsDefined(typeof(SerializableAttribute), false))
                && t.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, Type.EmptyTypes, null) != null)
                .Distinct().OrderBy(t => t.FullName).ToArray();
        }

        internal static void Draw(Type contract, Type current, bool unity, Action<object> select)
        {
            var choices = Choices(contract, unity);
            if (!GUILayout.Button(current?.Name ?? $"Choose {contract.Name}", EditorStyles.popup)) return;
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("None"), current == null, () => select(null));
            foreach (var choice in choices)
            {
                if (choice == current) menu.AddDisabledItem(new GUIContent(choice.FullName), true);
                else menu.AddItem(new GUIContent(choice.FullName.Replace('.', '/')), false,
                    () => select(Activator.CreateInstance(choice, true)));
            }
            if (choices.Length == 0) menu.AddDisabledItem(new GUIContent("No concrete types"));
            menu.ShowAsContext();
        }

        internal static void DrawReference(FieldInfo field, SerializedProperty property)
        {
            var owner = property.serializedObject.targetObject;
            string path = property.propertyPath;
            EditorGUILayout.LabelField(property.displayName, EditorStyles.boldLabel);
            Draw(field.FieldType, property.managedReferenceValue?.GetType(), true, value =>
            {
                if (!owner) return;
                using var data = new SerializedObject(owner);
                using var target = data.FindProperty(path);
                if (target == null) return;
                target.managedReferenceValue = value;
                data.ApplyModifiedProperties();
            });
            if (property.managedReferenceValue != null) EditorGUILayout.PropertyField(property, true);
        }
    }
}
