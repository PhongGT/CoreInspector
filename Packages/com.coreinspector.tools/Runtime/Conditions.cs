using UnityEngine;

namespace CoreInspector
{
    public abstract class ConditionAttribute : PropertyAttribute
    {
        public string Condition { get; }

        protected ConditionAttribute(string condition) => Condition = condition;
    }

    public sealed class ShowIfAttribute : ConditionAttribute
    {
        public ShowIfAttribute(string condition) : base(condition) { }
    }

    public sealed class HideIfAttribute : ConditionAttribute
    {
        public HideIfAttribute(string condition) : base(condition) { }
    }

    public sealed class EnableIfAttribute : ConditionAttribute
    {
        public EnableIfAttribute(string condition) : base(condition) { }
    }

    public sealed class DisableIfAttribute : ConditionAttribute
    {
        public DisableIfAttribute(string condition) : base(condition) { }
    }
}
