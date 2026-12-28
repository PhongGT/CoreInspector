using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using OdinSerializer;
using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    internal sealed class OdinFields
    {
        private static readonly Dictionary<Type, FieldInfo[]> Cache = new();

        internal static FieldInfo[] Find(Type type)
        {
            if (Cache.TryGetValue(type, out var fields))
                return fields;

            var result = new List<FieldInfo>();
            foreach (var member in FormatterUtilities.GetSerializableMembers(type, SerializationPolicies.Unity))
            {
                if (member is FieldInfo field && !field.IsDefined(typeof(HideInInspector))
                    && UnitySerializationUtility.OdinWillSerialize(field, false))
                    result.Add(field);
            }

            return Cache[type] = result.ToArray();
        }

        private readonly Dictionary<FieldInfo, MatrixPanel> matrices = new();
        private readonly Dictionary<FieldInfo, NestedFieldDrawer> nested = new();
        private readonly Dictionary<FieldInfo, DictionaryDrawer> drawers = new();

        internal void Draw(UnityEngine.Object target)
        {
            if (target is not (SerializedMonoBehaviour or SerializedScriptableObject))
                return;

            var fields = Find(target.GetType());
            if (fields.Length == 0)
                return;

            bool header = false;
            foreach (var field in fields)
            {
                if (field.IsDefined(typeof(GroupAttribute))) continue;
                if (!header) EditorGUILayout.LabelField("Odin Serializer", EditorStyles.boldLabel);
                header = true;
                DrawField(target, field);
            }
        }

        internal void DrawField(UnityEngine.Object target, FieldInfo field)
        {
            object value = field.GetValue(target);
            string label = ObjectNames.NicifyVariableName(field.Name);
            if (field.IsDefined(typeof(TableMatrixAttribute)))
            {
                if (!matrices.TryGetValue(field, out var matrix))
                    matrices[field] = matrix = new MatrixPanel();
                matrix.Draw(target, field);
            }
            else if (field.FieldType.IsGenericType && field.FieldType.GetGenericTypeDefinition() == typeof(Dictionary<,>))
            {
                if (!drawers.TryGetValue(field, out var drawer))
                    drawers[field] = drawer = new DictionaryDrawer(field);
                drawer.Draw(target, label, (IDictionary)value);
            }
            else if (!DictionaryInput.Supports(field.FieldType) && NestedDraft.Supports(field.FieldType))
            {
                if (!nested.TryGetValue(field, out var editor))
                    nested[field] = editor = new NestedFieldDrawer();
                editor.Draw(target, field, label);
            }
            else
                EditorGUILayout.LabelField(label, Describe(value));
        }

        internal static string Describe(object value) => value switch
        {
            null => "null",
            UnityEngine.Object obj => obj ? obj.name : "null",
            string text => text,
            ICollection collection => $"{collection.Count} items",
            _ => value.GetType().IsValueType ? value.ToString() : value.GetType().Name
        };
    }
}





