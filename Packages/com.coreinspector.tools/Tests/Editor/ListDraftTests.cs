using System.Collections.Generic;
using NUnit.Framework;
using OdinSerializer;
using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    public sealed class ListDraftTests
    {
        private sealed class Skill
        {
            public List<int> Hits = new() { 1, 2, 3 };
        }

        private sealed class Config : SerializedScriptableObject
        {
            [OdinSerialize] public Dictionary<string, Skill> Skills = new();
        }

        [Test]
        public void ClassListEditsPreserveIdentityAndUndo()
        {
            var owner = ScriptableObject.CreateInstance<Config>();
            try
            {
                var skill = new Skill();
                owner.Skills.Add("A", skill);
                var original = skill.Hits;
                var field = typeof(Config).GetField(nameof(Config.Skills));
                var edit = new DictionaryEdit(owner.Skills, field.FieldType.GetGenericArguments(), "A");
                edit.Root.Open();
                var hits = edit.Root.Fields[0].node;
                hits.Open();
                var list = hits.ListItems;
                list.Add();
                list[3].Replace(8);
                list.Move(3, 0);
                list.Remove(2);
                list[1].Replace(5);
                CollectionAssert.AreEqual(new[] { 1, 2, 3 }, original);
                Undo.IncrementCurrentGroup();
                Assert.IsNull(edit.Apply(owner, field));
                Assert.AreSame(original, skill.Hits);
                CollectionAssert.AreEqual(new[] { 8, 5, 3 }, skill.Hits);
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                CollectionAssert.AreEqual(new[] { 1, 2, 3 }, owner.Skills["A"].Hits);
            }
            finally
            {
                Undo.ClearUndo(owner);
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void DictionaryOfListsSupportsNullAndNestedClass()
        {
            var map = new Dictionary<int, List<Skill>> { [1] = null };
            var root = new NestedDraft(map.GetType(), map);
            root.Open();
            var value = root.Rows[0].value;
            value.Replace(new List<Skill>());
            value.Open();
            value.ListItems.Add();
            var item = value.ListItems[0];
            item.Replace(new Skill());
            item.Open();
            var hits = item.Fields[0].node;
            hits.Open();
            hits.ListItems.Move(0, 2);
            Assert.IsNull(map[1]);
            Assert.IsNull(root.Validate());
            root.Commit();
            CollectionAssert.AreEqual(new[] { 2, 3, 1 }, map[1][0].Hits);
        }

        [Test]
        public void ExternalReorderInvalidatesDraft()
        {
            var live = new List<int> { 1, 2 };
            var list = new ListDraft(live);
            list.Remove(1);
            live.Reverse();
            Assert.IsNotNull(list.Validate());
            CollectionAssert.AreEqual(new[] { 2, 1 }, live);
        }

        [Test]
        public void InvalidMovesAndRemovingLastElementAreSafe()
        {
            var live = new List<string> { "X" };
            var list = new ListDraft(live);
            list.Move(0, -1);
            list.Move(0, 1);
            Assert.AreEqual("X", list[0].Value);
            list.Remove(0);
            list.Commit();
            Assert.IsEmpty(live);
        }
    }
}
