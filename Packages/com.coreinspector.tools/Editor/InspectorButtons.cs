using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CoreInspector
{

    internal static class InspectorButtons
    {
        private static readonly Dictionary<Type, List<Button>> Cache = new();



        private sealed class Button
        {
            public MethodInfo Method { get; }
            public string Label { get; }
            public Color Tint { get; }

            public Button(MethodInfo method, ButtonAttribute button)
            {
                Method = method;
                Label = button.Label ?? ObjectNames.NicifyVariableName(method.Name);
                Tint = method.GetCustomAttribute<GUIColorAttribute>()?.Color ?? Color.white;
            }
        }

        internal static bool Supported(MethodInfo method) =>
            !method.IsStatic && !method.ContainsGenericParameters && method.ReturnType == typeof(void)
            && method.GetParameters().Length == 0;

        private static List<Button> Find(Type type)
        {
            if (Cache.TryGetValue(type, out var buttons))
                return buttons;

            buttons = new List<Button>();
            foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            {
                var button = method.GetCustomAttribute<ButtonAttribute>();
                if (button != null)
                    buttons.Add(new Button(method, button));
            }
            Cache.Add(type, buttons);
            return buttons;
        }

        internal static void Draw(Editor editor)
        {
            if (editor.target is not (MonoBehaviour or ScriptableObject))
                return;

            foreach (var button in Find(editor.target.GetType()))
            {
                if (!Supported(button.Method))
                {
                    EditorGUILayout.HelpBox($"{button.Label} requires a parameterless void method.", MessageType.Warning);
                    continue;
                }

                var previous = GUI.color;
                try
                {
                    GUI.color *= button.Tint;
                    if (GUILayout.Button(button.Label))
                        Invoke(button.Method, editor.targets, button.Label);
                }
                finally
                {
                    GUI.color = previous;
                }
            }
        }

        internal static void Invoke(MethodInfo method, Object[] targets, string label)
        {
            Undo.RecordObjects(targets, label);
            foreach (var target in targets)
            {
                if (!target || !method.DeclaringType.IsInstanceOfType(target))
                    continue;

                try
                {
                    method.Invoke(target, null);
                }
                catch (TargetInvocationException ex)
                {
                    Debug.LogException(ex.InnerException ?? ex, target);
                }
                finally
                {
                    if (target && PrefabUtility.IsPartOfPrefabInstance(target))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                }
            }
        }
    }

    [CanEditMultipleObjects]
    [CustomEditor(typeof(MonoBehaviour), true, isFallback = true)]
    internal class ComponentInspector : Editor
    {
        private readonly OdinFields odinFields = new();

        private InspectorLayout layout;

        protected virtual void OnDisable()
        {
            layout?.Dispose();
            layout = null;
        }

        public override void OnInspectorGUI()
        {
            if (!target) return;
            layout ??= new InspectorLayout(serializedObject, odinFields);
            if (layout.Active) layout.Draw();
            else DrawDefaultInspector();
            if (!serializedObject.isEditingMultipleObjects)
                odinFields.Draw(target);
            InspectorButtons.Draw(this);
        }
    }

    [CanEditMultipleObjects]
    [CustomEditor(typeof(ScriptableObject), true, isFallback = true)]
    internal sealed class AssetInspector : ComponentInspector { }
}



