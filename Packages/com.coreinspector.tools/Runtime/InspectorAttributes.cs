using System;
using UnityEngine;

namespace CoreInspector
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ButtonAttribute : Attribute
    {
        public string Label { get; }
        public ButtonAttribute(string label = null) => Label = label;
    }

    public sealed class ReadOnlyAttribute : PropertyAttribute { }
    public sealed class EnumToggleButtonsAttribute : PropertyAttribute { }

    public sealed class TitleAttribute : PropertyAttribute
    {
        public string Text { get; }
        public TitleAttribute(string text) => Text = text;
    }

    public sealed class InfoBoxAttribute : PropertyAttribute
    {
        public string Text { get; }
        public InfoBoxAttribute(string text) => Text = text;
    }

    public sealed class RequiredAttribute : PropertyAttribute
    {
        public string Message { get; }
        public RequiredAttribute(string message = null) => Message = message;
    }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method)]
    public sealed class GUIColorAttribute : PropertyAttribute
    {
        public Color Color { get; }
        public GUIColorAttribute(float r, float g, float b, float a = 1f)
            => Color = new Color(r, g, b, a);
    }

    public sealed class ProgressBarAttribute : PropertyAttribute
    {
        public float Min { get; }
        public float Max { get; }
        public string ColorName { get; }

        public ProgressBarAttribute(float min, float max, string color = null)
        {
            Min = min;
            Max = max;
            ColorName = color;
        }
    }
}
