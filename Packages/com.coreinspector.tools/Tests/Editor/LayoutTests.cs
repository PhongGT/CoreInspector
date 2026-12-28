using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    public sealed class LayoutTests
    {
        private sealed class Example : ScriptableObject
        {
            [BoxGroup("Combat"), FoldoutGroup("Combat/Damage", true)]
            public int damage = 5;
            [FoldoutGroup("Combat/Damage")]
            public int critical = 2;
            [HorizontalGroup("Row"), VerticalGroup("Row/Left")]
            public bool enabledSkill = true;
            [VerticalGroup("Row/Right")]
            public float rate = 1;
            [TabGroup("Modes", "A"), ValueDropdown(nameof(Names))]
            public string mode = "Fire";
            [TabGroup("Modes", "B"), PreviewField(48), InlineEditor]
            public ScriptableObject asset = null;
            [ListDrawerSettings(NumberOfItemsPerPage = 2)]
            public List<ScriptableObject> references = new();
            private string[] Names => new[] { "Fire", "Ice" };
            private static IEnumerable<int> GetSizes() => new[] { 1, 2 };
        }

        [Test]
        public void GroupsCombineAtSharedPathsInFieldOrder()
        {
            var root = new InspectorGroup();
            foreach (var name in new[] { "damage", "critical", "enabledSkill", "rate", "mode", "asset" })
                root.Add(name, typeof(Example).GetField(name));
            Assert.AreEqual(3, root.Children.Count);
            var box = root.Children[0];
            Assert.IsInstanceOf<BoxGroupAttribute>(box.Style);
            Assert.IsInstanceOf<FoldoutGroupAttribute>(box.Children[0].Style);
            Assert.AreEqual(2, box.Children[0].Children.Count);
            var row = root.Children[1];
            Assert.IsInstanceOf<HorizontalGroupAttribute>(row.Style);
            Assert.IsInstanceOf<VerticalGroupAttribute>(row.Children[1].Style);
            var tabs = root.Children[2];
            Assert.IsInstanceOf<TabGroupAttribute>(tabs.Style);
            Assert.AreEqual("mode", tabs.Children[0].Children[0].Name);
            Assert.AreEqual("asset", tabs.Children[1].Children[0].Name);
        }

        [Test]
        public void DropdownReadsPropertyMethodAndExpression()
        {
            var example = ScriptableObject.CreateInstance<Example>();
            try
            {
                CollectionAssert.AreEqual(new[] { "Fire", "Ice" }, DropdownDrawer.Options(example, "Names"));
                CollectionAssert.AreEqual(new[] { 1, 2 }, DropdownDrawer.Options(example, "GetSizes"));
                CollectionAssert.AreEqual(new[] { "Fire", "Ice" }, DropdownDrawer.Options(example, "@Names"));
                Assert.Throws<ArgumentException>(() => DropdownDrawer.Options(example, "damage"));
            }
            finally { UnityEngine.Object.DestroyImmediate(example); }
        }

        [TestCase(0, 0, 10, 0, 0, 1)]
        [TestCase(5, 9, 2, 4, 5, 3)]
        [TestCase(5, -1, 0, 0, 1, 5)]
        public void PagingClamps(int count, int page, int size, int start, int end, int pages)
        {
            Assert.AreEqual((start, end, pages), ListPanel.Range(count, page, size));
        }

        [Test]
        public void NestedListsReadFieldSettings()
        {
            var draft = new NestedDraft(typeof(List<ScriptableObject>), new List<ScriptableObject>());
            draft.Configure(typeof(Example).GetField("references"));
            Assert.IsTrue(draft.Expanded);
            Assert.AreEqual(2, draft.Settings.NumberOfItemsPerPage);
        }

        [Test]
        public void ReferenceDeletionRemovesExactlyOneElement()
        {
            var example = ScriptableObject.CreateInstance<Example>();
            try
            {
                example.references.Add(example);
                example.references.Add(null);
                using var data = new SerializedObject(example);
                using var layout = new InspectorLayout(data, new OdinFields());
                Assert.IsTrue(layout.Active);
                var property = data.FindProperty("references");
                ListPanel.Delete(property, 0);
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.AreEqual(1, example.references.Count);
                Assert.IsNull(example.references[0]);
            }
            finally { UnityEngine.Object.DestroyImmediate(example); }
        }
    }
}

