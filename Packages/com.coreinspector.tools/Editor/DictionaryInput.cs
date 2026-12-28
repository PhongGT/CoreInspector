using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CoreInspector
{
    internal static class DictionaryInput
    {
        internal static bool Supports(Type type) =>
            type == typeof(string) || type == typeof(int) || type == typeof(float) ||
            type == typeof(bool) || type == typeof(long) || type == typeof(double) ||
            type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Color) ||
            type == typeof(Vector2Int) || type == typeof(Vector3Int) ||
            type.IsEnum || typeof(Object).IsAssignableFrom(type);

        internal static object Draw(Type type, object value, bool scene)
        {
            if (type == typeof(string)) return EditorGUILayout.TextField((string)value ?? "");
            if (type == typeof(int)) return EditorGUILayout.IntField((int)value);
            if (type == typeof(long)) return EditorGUILayout.LongField((long)value);
            if (type == typeof(float)) return EditorGUILayout.FloatField((float)value);
            if (type == typeof(double)) return EditorGUILayout.DoubleField((double)value);
            if (type == typeof(bool)) return EditorGUILayout.Toggle((bool)value);
            if (type == typeof(Color)) return EditorGUILayout.ColorField((Color)value);
            if (type == typeof(Vector2)) return EditorGUILayout.Vector2Field("", (Vector2)value);
            if (type == typeof(Vector3)) return EditorGUILayout.Vector3Field("", (Vector3)value);
            if (type == typeof(Vector2Int)) return EditorGUILayout.Vector2IntField("", (Vector2Int)value);
            if (type == typeof(Vector3Int)) return EditorGUILayout.Vector3IntField("", (Vector3Int)value);
            if (type.IsEnum) return EditorGUILayout.EnumPopup((Enum)value);
            if (typeof(Object).IsAssignableFrom(type))
                return EditorGUILayout.ObjectField((Object)value, type, scene);

            EditorGUILayout.LabelField(OdinFields.Describe(value));
            return value;
        }
    }
}
