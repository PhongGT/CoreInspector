using System;
using System.Collections;
using System.Collections.Generic;

namespace CoreInspector
{
    internal sealed class ListDraft
    {
        private readonly IList source;
        private readonly Type elementType;
        private readonly object[] snapshot;
        private readonly List<NestedDraft> items = new();

        internal int Count => items.Count;
        internal NestedDraft this[int index] => items[index];

        internal ListDraft(IList source)
        {
            this.source = source;
            elementType = source.GetType().GetGenericArguments()[0];
            snapshot = new object[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                snapshot[i] = source[i];
                items.Add(new NestedDraft(elementType, snapshot[i]));
            }
        }

        internal void Add() => items.Add(NestedDraft.Empty(elementType));

        internal void Remove(int index) => items.RemoveAt(index);

        internal void Move(int from, int to)
        {
            if (from == to || (uint)from >= Count || (uint)to >= Count) return;
            var item = items[from];
            items.RemoveAt(from);
            items.Insert(to, item);
        }

        internal string Validate()
        {
            const string stale = "List changed outside this draft. Cancel and reopen it.";
            if (source.Count != snapshot.Length) return stale;
            for (int i = 0; i < snapshot.Length; i++)
                if (!NestedDraft.Same(source[i], snapshot[i])) return stale;

            foreach (var item in items)
                if (item.Validate() is string error) return error;
            return null;
        }

        internal void Commit()
        {
            // Update the original collection so other references keep seeing this list.
            bool rewrite = Count != snapshot.Length;
            for (int i = 0; i < Count; i++)
            {
                items[i].Commit();
                rewrite |= i >= snapshot.Length || !NestedDraft.Same(snapshot[i], items[i].Value);
            }
            if (!rewrite) return;

            source.Clear();
            foreach (var item in items) source.Add(item.Value);
        }
    }
}
