using System;
using System.Collections.Generic;
using CoreInspector;
using OdinSerializer;
using UnityEngine;

namespace CoreInspectorSamples
{
    [CreateAssetMenu(menuName = "CoreInspector/Skill Library")]
    public sealed class SkillLibrary : SerializedScriptableObject
    {
        [Serializable]
        public sealed class Skill
        {
            public string name;
            public int power;
            public float cooldown;
        }

        [Serializable] public abstract class Effect { public float duration = 1; }
        [Serializable] public sealed class Burn : Effect { public int damage = 5; }
        [Serializable] public sealed class Freeze : Effect { public float slow = 0.5f; }

        [TableList(NumberOfItemsPerPage = 5)]
        public List<Skill> skills = new()
        {
            new Skill { name = "Fire", power = 20, cooldown = 3 },
            new Skill { name = "Ice", power = 15, cooldown = 2 }
        };

        [OdinSerialize, TableMatrix]
        public int[,] area = { {0, 1, 0}, {1, 2, 1}, {0, 1, 0} };

        [SerializeReference, Polymorphic]
        public Effect effect = new Burn();

        [OdinSerialize]
        public Dictionary<string, List<int>> waves = new() { ["Wave01"] = new() { 1, 2, 3 } };
    }
}
