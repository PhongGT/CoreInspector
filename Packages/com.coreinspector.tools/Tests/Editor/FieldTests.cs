using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    public sealed class FieldTests
    {
        private sealed class Example : ScriptableObject
        {
            [Required] public string title;
            [Required] public GameObject reference = null;
            [ReadOnly, GUIColor(1, 0, 0)] public int count;
            [Button] public void Increment() => count++;
            public void Invalid(int amount) => count += amount;
        }

        [TestCase(-5, 0f)]
        [TestCase(15, .5f)]
        [TestCase(40, 1f)]
        public void ProgressClamps(int value, float expected)
        {
            Assert.AreEqual(expected, ProgressBarDrawer.Fraction(value, new ProgressBarAttribute(10, 20)));
        }

        [Test]
        public void RequiredChecksEveryTarget()
        {
            var a = ScriptableObject.CreateInstance<Example>();
            var b = ScriptableObject.CreateInstance<Example>();
            try
            {
                a.title = "A";
                b.title = " ";
                using var data = new SerializedObject(new Object[] { a, b });
                Assert.IsTrue(FieldDrawer.Missing(data.FindProperty("title")));
                Assert.IsTrue(FieldDrawer.Missing(data.FindProperty("reference")));
                b.title = "B";
                data.Update();
                Assert.IsFalse(FieldDrawer.Missing(data.FindProperty("title")));
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }

        [Test]
        public void ButtonRunsOncePerObject()
        {
            var method = typeof(Example).GetMethod(nameof(Example.Increment));
            Assert.IsTrue(InspectorButtons.Supported(method));
            Assert.IsFalse(InspectorButtons.Supported(typeof(Example).GetMethod(nameof(Example.Invalid))));
            var a = ScriptableObject.CreateInstance<Example>();
            var b = ScriptableObject.CreateInstance<Example>();
            try
            {
                InspectorButtons.Invoke(method, new Object[] { a, b }, "Increment");
                Assert.AreEqual(1, a.count);
                Assert.AreEqual(1, b.count);
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }
    }
}
