using System.Collections.Generic;
using NUnit.Framework;
using OdinSerializer;
using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    public sealed class NestedDraftTests
    {
        private sealed class Stats
        {
            public int Power = 5;
            public Dictionary<string, int> Costs = new() { ["Fire"] = 4 };
        }

        private sealed class Data : SerializedScriptableObject
        {
            [OdinSerialize] public Dictionary<string, Stats> Entries = new();
        }

        [Test]
        public void SharedClassEditsAreDeferredAndUndoable()
        {
            var data = ScriptableObject.CreateInstance<Data>();
            try
            {
                var stats = new Stats();
                data.Entries["a"] = data.Entries["b"] = stats;
                var field = typeof(Data).GetField(nameof(Data.Entries));
                var edit = new DictionaryEdit(data.Entries, field.FieldType.GetGenericArguments(), "a");
                edit.Root.Open();
                edit.Root.Fields.Find(x => x.field.Name == "Power").node.Replace(12);
                var costs = edit.Root.Fields.Find(x => x.field.Name == "Costs").node;
                costs.Open();
                costs.Rows[0].value.Replace(9);
                Assert.AreEqual(5, stats.Power);
                Assert.AreEqual(4, stats.Costs["Fire"]);
                Undo.IncrementCurrentGroup();
                Assert.IsNull(edit.Apply(data, field));
                Assert.AreEqual(12, data.Entries["b"].Power);
                Assert.AreEqual(9, stats.Costs["Fire"]);
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Assert.AreEqual(5, data.Entries["a"].Power);
                Assert.AreEqual(4, data.Entries["a"].Costs["Fire"]);
            }
            finally
            {
                Undo.ClearUndo(data);
                Object.DestroyImmediate(data);
            }
        }

        [Test]
        public void NestedAddRenameRemoveAndDuplicateCheck()
        {
            var map = new Dictionary<int, Dictionary<string, int>>();
            var root = new NestedDraft(map.GetType(), map);
            root.Open();
            root.Add();
            var inner = root.Rows[0].value;
            inner.Replace(new Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase));
            inner.Open();
            inner.Add();
            inner.Rows[0].key.Replace("A");
            inner.Add();
            inner.Rows[1].key.Replace("a");
            Assert.IsNotNull(root.Validate());
            Assert.IsEmpty(map);
            inner.Remove(0);
            inner.Rows[0].key.Replace("B");
            inner.Rows[0].value.Replace(7);
            Assert.IsNull(root.Validate());
            root.Commit();
            Assert.AreEqual(7, map[0]["B"]);
        }

        [Test]
        public void ExternalChangesInvalidateDraft()
        {
            var stats = new Stats();
            var draft = new NestedDraft(typeof(Stats), stats);
            draft.Open();
            stats.Power++;
            Assert.IsNotNull(draft.Validate());
        }
    }
}
