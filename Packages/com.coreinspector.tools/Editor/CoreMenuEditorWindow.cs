using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CoreInspector
{
    public abstract class CoreMenuEditorWindow : EditorWindow
    {
        private readonly List<(string path, Object target)> entries = new();
        private Editor inspector;
        private Vector2 menuScroll;
        private Vector2 contentScroll;
        [SerializeField] private Object selected;
        [SerializeField] private string filter = "";
        private bool refresh = true;

        protected abstract void BuildMenu();

        protected void Add(string path, Object target)
        {
            if (target && !string.IsNullOrWhiteSpace(path)) entries.Add((path, target));
        }

        protected virtual void OnEnable() => refresh = true;
        protected virtual void OnProjectChange() { refresh = true; Repaint(); }
        protected virtual void OnDisable()
        {
            if (inspector) DestroyImmediate(inspector);
            inspector = null;
        }

        internal static bool Matches(string path, string search) =>
            string.IsNullOrEmpty(search) || path.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

        protected virtual void OnGUI()
        {
            if (refresh)
            {
                entries.Clear();
                BuildMenu();
                entries.Sort((a, b) => string.CompareOrdinal(a.path, b.path));
                if (!entries.Exists(e => e.target == selected))
                    selected = entries.Count == 0 ? null : entries[0].target;
                refresh = false;
            }

            using var split = new EditorGUILayout.HorizontalScope();
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(Mathf.Clamp(position.width * .34f, 160, 360))))
            {
                filter = EditorGUILayout.TextField(filter, EditorStyles.toolbarSearchField);
                using var view = new EditorGUILayout.ScrollViewScope(menuScroll);
                menuScroll = view.scrollPosition;
                foreach (var entry in entries)
                {
                    if (!entry.target || !Matches(entry.path, filter)) continue;
                    var label = new GUIContent(entry.path, entry.path);
                    if (GUILayout.Toggle(entry.target == selected, label, "Button") && selected != entry.target)
                    {
                        selected = entry.target;
                        contentScroll = Vector2.zero;
                        GUI.FocusControl(null);
                    }
                }
            }
            using var content = new EditorGUILayout.ScrollViewScope(contentScroll);
            contentScroll = content.scrollPosition;
            if (!selected)
            {
                EditorGUILayout.HelpBox("No assets found.", MessageType.Info);
                return;
            }
            EditorGUILayout.ObjectField(selected, typeof(Object), false);
            Editor.CreateCachedEditor(selected, null, ref inspector);
            if (inspector) inspector.OnInspectorGUI();
        }
    }

    internal sealed class CoreAssetBrowser : CoreMenuEditorWindow
    {
        [MenuItem("Tools/CoreInspector/Asset Browser")]
        private static void Open() => GetWindow<CoreAssetBrowser>("CoreInspector");

        protected override void BuildMenu()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Add(path.Substring("Assets/".Length), AssetDatabase.LoadAssetAtPath<ScriptableObject>(path));
            }
        }
    }
}
