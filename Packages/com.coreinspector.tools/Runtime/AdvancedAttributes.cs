using System;

namespace CoreInspector
{
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class TableListAttribute : Attribute
    {
        public int NumberOfItemsPerPage { get; set; } = 10;
        public bool IsReadOnly { get; set; }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class TableMatrixAttribute : Attribute
    {
        public bool IsReadOnly { get; set; }
        public bool Resizable { get; set; } = true;
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class PolymorphicAttribute : Attribute { }
}
