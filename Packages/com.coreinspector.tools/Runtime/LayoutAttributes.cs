using System;
using UnityEngine;

namespace CoreInspector
{
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
    public abstract class GroupAttribute : Attribute
    {
        public string Path { get; }
        protected GroupAttribute(string path) => Path = path;
    }

    public sealed class BoxGroupAttribute : GroupAttribute
    {
        public bool ShowLabel { get; set; } = true;
        public BoxGroupAttribute(string path) : base(path) { }
    }

    public sealed class FoldoutGroupAttribute : GroupAttribute
    {
        public bool Expanded { get; set; }
        public FoldoutGroupAttribute(string path, bool expanded = false) : base(path) => Expanded = expanded;
    }

    public sealed class HorizontalGroupAttribute : GroupAttribute
    {
        public HorizontalGroupAttribute(string path = "Row") : base(path) { }
    }

    public sealed class VerticalGroupAttribute : GroupAttribute
    {
        public VerticalGroupAttribute(string path = "Column") : base(path) { }
    }

    public sealed class TabGroupAttribute : GroupAttribute
    {
        public string TabName { get; }
        public TabGroupAttribute(string tabName) : this("Tabs", tabName) { }
        public TabGroupAttribute(string path, string tabName) : base(path) => TabName = tabName;
    }

    public sealed class ValueDropdownAttribute : PropertyAttribute
    {
        public string Source { get; }
        public ValueDropdownAttribute(string source) => Source = source;
    }

    public sealed class PreviewFieldAttribute : PropertyAttribute
    {
        public float Height { get; }
        public PreviewFieldAttribute(float height = 64) => Height = Mathf.Clamp(height, 24, 256);
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class InlineEditorAttribute : Attribute
    {
        public bool Expanded { get; set; }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class ListDrawerSettingsAttribute : Attribute
    {
        public bool Expanded { get; set; } = true;
        public bool ShowPaging { get; set; } = true;
        public int NumberOfItemsPerPage { get; set; } = 10;
        public bool ShowItemCount { get; set; } = true;
        public bool DraggableItems { get; set; } = true;
        public bool HideAddButton { get; set; }
        public bool HideRemoveButton { get; set; }
        public bool IsReadOnly { get; set; }
    }
}
