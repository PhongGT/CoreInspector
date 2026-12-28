using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    internal static class ListHandle
    {
        private const string DragKey = "CoreInspector.ListElement";

        internal static int Draw(object list, int index)
        {
            var rect = GUILayoutUtility.GetRect(58, EditorGUIUtility.singleLineHeight, GUILayout.Width(58));
            GUI.Label(rect, $"≡  [{index}]", EditorStyles.miniBoldLabel);
            if (!GUI.enabled) return -1;

            EditorGUIUtility.AddCursorRect(rect, MouseCursor.Pan);
            var evt = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive, rect);
            bool inside = rect.Contains(evt.mousePosition);
            switch (evt.GetTypeForControl(id))
            {
                case EventType.MouseDown when inside && evt.button == 0:
                    GUIUtility.hotControl = id;
                    evt.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == id:
                    GUIUtility.hotControl = 0;
                    evt.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == id:
                    GUIUtility.hotControl = 0;
                    DragAndDrop.PrepareStartDrag();
                    DragAndDrop.SetGenericData(DragKey, (list, index));
                    DragAndDrop.StartDrag($"Element {index}");
                    evt.Use();
                    break;
                case EventType.DragUpdated when inside:
                case EventType.DragPerform when inside:
                    if (DragAndDrop.GetGenericData(DragKey) is not System.ValueTuple<object, int> drag
                        || drag.Item1 != list) break;
                    DragAndDrop.visualMode = DragAndDropVisualMode.Move;
                    bool drop = evt.type == EventType.DragPerform;
                    if (drop) DragAndDrop.AcceptDrag();
                    evt.Use();
                    return drop ? drag.Item2 : -1;
            }
            return -1;
        }
    }
}

