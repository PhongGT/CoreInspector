using NUnit.Framework;
using UnityEngine;

namespace CoreInspector
{
    public sealed class ExpressionResolverTests
    {
        private class Parent
        {
            private bool Active => true;
        }

        private sealed class Model : Parent
        {
            public int Damage = 6;
            public float Rate => 0.5f;
            public string Name => "Fire";
            public Model Other => null;
        }

        [TestCase("@this.Active && Damage * 2 + 1 == 13")]
        [TestCase("@(Damage + 2) * Rate >= 4f")]
        [TestCase("@Other == null || Other.Damage > 0")]
        [TestCase("@!(Other != null && Other.Active)")]
        [TestCase("@Name == \"Fire\" && Name.Length == 4")]
        [TestCase("@Damage % 4 == 2 && -Damage < 0")]
        [TestCase("@Active ? true : Other.Active")]
        [TestCase("Active")]
        public void EvaluatesCondition(string expression)
        {
            Assert.IsTrue(ExpressionResolver.EvaluateCondition(new Model(), expression));
        }

        [TestCase("@Damage +")]
        [TestCase("@Missing")]
        [TestCase("@Active()")]
        [TestCase("@Damage")]
        [TestCase("@(Active")]
        [TestCase("@Damage = 1")]
        public void RejectsInvalidCondition(string expression)
        {
            Assert.Throws<System.ArgumentException>(() =>
                ExpressionResolver.EvaluateCondition(new Model(), expression));
        }

        [Test]
        public void ReadsLiveValues()
        {
            const string expression = "@Damage > 0 ? Damage : 0";
            var model = new Model();
            Assert.AreEqual(6, ExpressionResolver.Evaluate(model, expression));
            model.Damage = -1;
            Assert.AreEqual(0, ExpressionResolver.Evaluate(model, expression));
            Assert.AreEqual(6, ExpressionResolver.Evaluate(new Model(), expression));
        }

        [Test]
        public void MixedSelectionDisablesEditing()
        {
            var first = new GameObject();
            var second = new GameObject();
            try
            {
                second.SetActive(false);
                var targets = new Object[] { first, second };
                const string condition = "@this.activeSelf";
                Assert.AreEqual(ConditionDrawer.State.Disabled,
                    ConditionDrawer.Resolve(new ShowIfAttribute(condition), targets));
                first.SetActive(false);
                Assert.AreEqual(ConditionDrawer.State.Hidden,
                    ConditionDrawer.Resolve(new ShowIfAttribute(condition), targets));
                Assert.AreEqual(ConditionDrawer.State.Visible,
                    ConditionDrawer.Resolve(new HideIfAttribute(condition), targets));
                Assert.AreEqual(ConditionDrawer.State.Disabled,
                    ConditionDrawer.Resolve(new EnableIfAttribute(condition), targets));
                Assert.AreEqual(ConditionDrawer.State.Visible,
                    ConditionDrawer.Resolve(new DisableIfAttribute(condition), targets));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }
    }
}
