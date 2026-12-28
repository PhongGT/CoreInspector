using System.Collections.Generic;
using NUnit.Framework;
using OdinSerializer;
using UnityEngine;

namespace CoreInspector
{
    public sealed class OdinIntegrationTests
    {
        private interface IEffect { }
        private sealed class Burn : IEffect { public int Damage; }

        private sealed class Example : SerializedScriptableObject
        {
            public int level = 1;
            [OdinSerialize] public Dictionary<string, IEffect> effects = new();
        }

        private sealed class ComponentExample : SerializedMonoBehaviour
        {
            [OdinSerialize] public Dictionary<int, GameObject> targets = new();
        }

        [Test]
        public void PreviewIncludesOnlyOdinFields()
        {
            var fields = OdinFields.Find(typeof(Example));
            Assert.AreEqual(1, fields.Length);
            Assert.AreEqual("effects", fields[0].Name);
        }

        [Test]
        public void AssetClonePreservesPolymorphismAndSharedReferences()
        {
            var source = ScriptableObject.CreateInstance<Example>();
            Example copy = null;
            try
            {
                var effect = new Burn { Damage = 27 };
                source.effects.Add("a", effect);
                source.effects.Add("b", effect);
                copy = Object.Instantiate(source);
                Assert.AreEqual(27, ((Burn)copy.effects["a"]).Damage);
                Assert.AreSame(copy.effects["a"], copy.effects["b"]);
                Assert.AreNotSame(effect, copy.effects["a"]);
            }
            finally
            {
                Object.DestroyImmediate(copy);
                Object.DestroyImmediate(source);
            }
        }

        [Test]
        public void ComponentCloneRemapsUnityReference()
        {
            var owner = new GameObject();
            GameObject copy = null;
            try
            {
                owner.AddComponent<ComponentExample>().targets.Add(2, owner);
                copy = Object.Instantiate(owner);
                Assert.AreSame(copy, copy.GetComponent<ComponentExample>().targets[2]);
            }
            finally
            {
                Object.DestroyImmediate(copy);
                Object.DestroyImmediate(owner);
            }
        }
    }
}
