using System;
using System.Collections.Generic;
using NUnit.Framework;
using OdinSerializer;
using UnityEditor;
using UnityEngine;

namespace CoreInspector
{
    public sealed class AdvancedTests
    {
        private interface IEffect { }
        [Serializable] private sealed class Fire : IEffect { public int damage = 8; }
        private sealed class Slow : IEffect { }
        private abstract class AbstractEffect : IEffect { }
        [Serializable] private sealed class Row
        {
            public int level = 1;
            [HideInInspector] public int hidden = 2;
            public string label = "A";
        }

        private sealed class Config : SerializedScriptableObject
        {
            [TableList] public List<Row> rows = new() { new Row() };
            [OdinSerialize, TableMatrix] public int[,] cells = { {1, 2}, {3, 4} };
            [SerializeReference, Polymorphic] public IEffect effect = new Fire();
        }

        [Test]
        public void TableColumnsRespectHiddenFields()
        {
            var config = ScriptableObject.CreateInstance<Config>();
            try
            {
                using var data = new SerializedObject(config);
                using var layout = new InspectorLayout(data, new OdinFields());
                Assert.IsTrue(layout.Active);
                var row = data.FindProperty("rows").GetArrayElementAtIndex(0);
                CollectionAssert.AreEqual(new[] { "level", "label" }, TableListPanel.Columns(row));
                row.FindPropertyRelative("level").intValue = 6;
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.AreEqual(6, config.rows[0].level);
                Assert.AreEqual(SerializedPropertyType.ManagedReference, data.FindProperty("effect").propertyType);
            }
            finally { UnityEngine.Object.DestroyImmediate(config); }
        }

        [Test]
        public void MatrixSurvivesResizeAndClone()
        {
            var config = ScriptableObject.CreateInstance<Config>();
            Config copy = null;
            try
            {
                Assert.IsTrue(Array.Exists(OdinFields.Find(typeof(Config)), f => f.Name == "cells"));
                config.cells = (int[,])MatrixPanel.Resize(config.cells, typeof(int), 3, 1);
                copy = UnityEngine.Object.Instantiate(config);
                Assert.AreEqual(3, copy.cells[1, 0]);
                Assert.AreEqual(0, copy.cells[2, 0]);
                Assert.AreEqual(1, copy.cells.GetLength(1));
                Assert.AreNotSame(config.cells, copy.cells);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void TypeChoicesDistinguishUnityAndOdin()
        {
            CollectionAssert.Contains(TypePicker.Choices(typeof(IEffect), true), typeof(Fire));
            CollectionAssert.DoesNotContain(TypePicker.Choices(typeof(IEffect), true), typeof(Slow));
            CollectionAssert.Contains(TypePicker.Choices(typeof(IEffect), false), typeof(Slow));
            CollectionAssert.DoesNotContain(TypePicker.Choices(typeof(IEffect), false), typeof(AbstractEffect));
        }

        [TestCase("skills", true)]
        [TestCase("ice", false)]
        [TestCase("", true)]
        public void MenuFiltersAssetPaths(string query, bool expected)
        {
            Assert.AreEqual(expected, CoreMenuEditorWindow.Matches("Skills/Fire.asset", query));
        }
    }
}
