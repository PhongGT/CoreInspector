using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    internal sealed class InspectorGroup
    {
        internal readonly List<InspectorGroup> Children = new();
        internal readonly string Name;
        internal readonly FieldInfo Field;
        internal GroupAttribute Style { get; private set; }
        private readonly bool leaf;
        private bool expanded;
        private int tab;
        private string[] labels;

        internal InspectorGroup(string name = "", FieldInfo field = null, bool leaf = false)
        {
            Name = name;
            Field = field;
            this.leaf = leaf;
        }

        private InspectorGroup Child(string name)
        {
            var child = Children.Find(c => !c.leaf && c.Name == name);
            if (child != null) return child;
            child = new InspectorGroup(name);
            Children.Add(child);
            labels = null;
            return child;
        }

        internal void Add(string name, FieldInfo field)
        {
            var parent = this;
            if (field != null)
            {
                string prefix = "";
                foreach (var group in field.GetCustomAttributes<GroupAttribute>().OrderBy(g => g.Path?.Length ?? 0))
                {
                    string path = group.Path?.Trim('/');
                    if (string.IsNullOrWhiteSpace(path)) continue;
                    string relative = path.StartsWith(prefix, StringComparison.Ordinal) ? path.Substring(prefix.Length) : path;
                    foreach (var part in relative.Split('/'))
                        if (part.Length > 0) parent = parent.Child(part);

                    if (parent.Style == null)
                    {
                        parent.Style = group;
                        parent.expanded = group is FoldoutGroupAttribute { Expanded: true };
                    }
                    prefix = path + "/";
                    if (group is TabGroupAttribute tabs)
                    {
                        parent = parent.Child(tabs.TabName ?? "Tab");
                        prefix += tabs.TabName + "/";
                    }
                }
            }
            parent.Children.Add(new InspectorGroup(name, field, true));
            parent.labels = null;
        }

        internal void Draw(Action<InspectorGroup> drawField)
        {
            if (leaf)
            {
                drawField(this);
                return;
            }

            using var panel = new EditorGUILayout.VerticalScope(Style is BoxGroupAttribute
                ? EditorStyles.helpBox : GUIStyle.none);
            switch (Style)
            {
                case BoxGroupAttribute { ShowLabel: true }:
                    EditorGUILayout.LabelField(Name, EditorStyles.boldLabel);
                    break;
                case FoldoutGroupAttribute _:
                    expanded = EditorGUILayout.Foldout(expanded, Name, true);
                    if (!expanded) return;
                    break;
                case TabGroupAttribute _:
                    labels ??= Children.Select(c => c.Name).ToArray();
                    tab = GUILayout.Toolbar(tab, labels);
                    if (tab >= 0 && tab < Children.Count) Children[tab].Draw(drawField);
                    return;
                case HorizontalGroupAttribute _:
                    DrawRow(drawField);
                    return;
            }

            foreach (var child in Children) child.Draw(drawField);
        }

        private void DrawRow(Action<InspectorGroup> drawField)
        {
            using var row = new EditorGUILayout.HorizontalScope();
            float old = EditorGUIUtility.labelWidth;
            try
            {
                EditorGUIUtility.labelWidth = Mathf.Min(old, EditorGUIUtility.currentViewWidth / (Children.Count * 2.5f));
                foreach (var child in Children)
                {
                    using var column = new EditorGUILayout.VerticalScope(GUILayout.MinWidth(30));
                    child.Draw(drawField);
                }
            }
            finally
            {
                EditorGUIUtility.labelWidth = old;
            }
        }
    }
}
