using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrashEmpire
{
    // Scene instances start leased at their authored positions. Capacity never grows.
    internal sealed class ScenePool<T> where T : Component
    {
        readonly Stack<T> available;
        readonly HashSet<T> leased;

        public int Available => available.Count;
        public int Active => leased.Count;

        public ScenePool(T[] instances)
        {
            available = new Stack<T>(instances.Length);
            leased = new HashSet<T>(instances);
            if (leased.Count != instances.Length || leased.Contains(null))
                throw new ArgumentException("Pool entries must be distinct scene objects.", nameof(instances));
        }

        public void Return(T item)
        {
            if (!leased.Remove(item))
                throw new InvalidOperationException("Item was not leased by this pool.");
            item.gameObject.SetActive(false);
            available.Push(item);
        }

        public T Rent(Transform parent, Vector3 position)
        {
            var item = available.Pop();
            leased.Add(item);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localRotation = Quaternion.identity;
            item.gameObject.SetActive(true);
            return item;
        }
    }
}
