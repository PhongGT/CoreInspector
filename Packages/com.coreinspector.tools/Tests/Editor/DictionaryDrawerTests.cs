using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using OdinSerializer;
using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    public sealed class DictionaryDrawerTests
    {
        private sealed class Example : SerializedScriptableObject
        {
            [OdinSerialize] public Dictionary<string, int> values = new();
            [OdinSerialize, ReadOnly] public Dictionary<string, int> locked = new();
        }

        private static readonly FieldInfo Field = typeof(Example).GetField(nameof(Example.values));
        private Example owner;

        [SetUp]
        public void Create()
        {
            owner = ScriptableObject.CreateInstance<Example>();
            owner.values.Add("A", 3);
        }

        [TearDown]
        public void Release()
        {
            Undo.ClearUndo(owner);
            Object.DestroyImmediate(owner);
        }

        private DictionaryEdit Draft(string key = null) =>
            new DictionaryEdit(owner.values, Field.FieldType.GetGenericArguments(), key);

        [Test]
        public void AddRenameUpdateAndRemove()
        {
            owner.values = null;
            var draft = Draft();
            draft.Key = "B";
            draft.Value = 7;
            Assert.IsNull(draft.Apply(owner, Field));
            Assert.AreEqual(7, owner.values["B"]);
            draft = Draft("B");
            draft.Key = "C";
            draft.Value = 9;
            Assert.IsNull(draft.Apply(owner, Field));
            Assert.IsFalse(owner.values.ContainsKey("B"));
            Assert.AreEqual(9, owner.values["C"]);
            draft = Draft("C");
            draft.Value = 11;
            Assert.IsNull(draft.Apply(owner, Field));
            Assert.AreEqual(11, owner.values["C"]);
            Assert.IsNull(Draft("C").Apply(owner, Field, true));
            Assert.IsEmpty(owner.values);
        }

        [Test]
        public void DuplicateAndNullKeysLeaveDataIntact()
        {
            owner.values.Add("B", 8);
            var draft = Draft("A");
            draft.Key = "B";
            Assert.IsNotNull(draft.Apply(owner, Field));
            draft.Key = null;
            Assert.IsNotNull(draft.Apply(owner, Field));
            Assert.AreEqual(3, owner.values["A"]);
            Assert.AreEqual(8, owner.values["B"]);
        }

        [Test]
        public void StaleDraftCannotOverwriteNewValue()
        {
            var draft = Draft("A");
            draft.Value = 4;
            Assert.AreEqual(3, owner.values["A"]);
            owner.values["A"] = 10;
            Assert.IsNotNull(draft.Apply(owner, Field));
            Assert.AreEqual(10, owner.values["A"]);
        }

        [Test]
        public void ReadOnlyFieldRejectsChanges()
        {
            var field = typeof(Example).GetField(nameof(Example.locked));
            var draft = new DictionaryEdit(owner.locked, field.FieldType.GetGenericArguments());
            Assert.IsNotNull(draft.Apply(owner, field));
            Assert.IsEmpty(owner.locked);
        }

        [Test]
        public void UndoRestoresRemovedEntry()
        {
            Undo.IncrementCurrentGroup();
            Assert.IsNull(Draft("A").Apply(owner, Field, true));
            Assert.IsEmpty(owner.values);
            Undo.FlushUndoRecordObjects();
            Undo.PerformUndo();
            Assert.AreEqual(3, owner.values["A"]);
        }
    }
}
