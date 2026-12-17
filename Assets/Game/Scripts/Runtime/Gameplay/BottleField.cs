using System;
using UnityEngine;

namespace TrashEmpire
{
    internal sealed class BottleField
    {
        readonly Transform[] items;
        readonly Transform storage;
        readonly ScenePool<Transform> pool;
        readonly SupplyBin[] bins;
        readonly bool[] original;
        readonly int streetCount;
        public Transform Reserved { get; private set; }

        public BottleField(Transform[] street, Transform[] containers, Transform bottlePrefab, Transform poolParent, ShiftConfig config)
        {
            if (street.Length == 0 || containers.Length == 0)
                throw new ArgumentException("Missing street bottles or supply bins.");

            bins = new SupplyBin[containers.Length];
            for (int i = 0; i < bins.Length; i++)
                bins[i] = new SupplyBin(containers[i], config);

            // Reserve enough stock even when no street items have been collected.
            items = new Transform[street.Length + bins.Length * config.bottlesPerBin];
            streetCount = street.Length;
            original = new bool[items.Length];
            Array.Copy(street, items, street.Length);
            Array.Fill(original, true, 0, street.Length);
            storage = new GameObject("Bottle pool").transform;
            storage.SetParent(poolParent, false);
            for (int i = street.Length; i < items.Length; i++)
                items[i] = UnityEngine.Object.Instantiate(bottlePrefab, storage);
            pool = new ScenePool<Transform>(items);
            for (int i = street.Length; i < items.Length; i++) pool.Return(items[i]);
        }

        internal void Capture(ShiftSnapshot data)
        {
            data.street = new bool[streetCount];
            Array.Copy(original, data.street, streetCount);
            data.bins = Array.ConvertAll(bins, bin => bin.Capture());
        }

        internal bool Compatible(ShiftSnapshot data)
        {
            if (data.street?.Length != streetCount || data.bins?.Length != bins.Length) return false;
            for (int i = 0; i < bins.Length; i++)
                if (!bins[i].Compatible(data.bins[i])) return false;
            return true;
        }

        internal void Restore(ShiftSnapshot data)
        {
            for (int i = 0; i < streetCount; i++)
                if (!data.street[i]) Take(items[i]);
            for (int i = 0; i < bins.Length; i++) bins[i].Restore(data.bins[i], pool);
        }

        public void Tick(float seconds)
        {
            foreach (var bin in bins) bin.Tick(seconds, pool);
        }

        public Transform Nearest(Vector3 position, float radius = float.PositiveInfinity, bool streetOnly = false)
        {
            Transform closest = null;
            float best = radius * radius;
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                if (item == Reserved || !item.gameObject.activeSelf || (streetOnly && !original[i])) continue;
                var delta = position - item.position;
                float distance = delta.x * delta.x + delta.z * delta.z;
                if (distance >= best) continue;
                closest = item;
                best = distance;
            }
            return closest;
        }

        public Transform Reserve(Vector3 position) =>
            Reserved = Nearest(position, streetOnly: true) ?? Nearest(position);

        public bool Take(Transform item)
        {
            int index = Array.IndexOf(items, item);
            if (index < 0) throw new ArgumentException("Unknown bottle.", nameof(item));
            pool.Return(item);
            if (item == Reserved) Reserved = null;
            if (!original[index])
            {
                foreach (var bin in bins)
                    if (bin.Remove(item)) break;
                item.SetParent(storage, false);
                return false;
            }

            original[index] = false;
            if (item.parent.TryGetComponent<MeshRenderer>(out var pile))
            {
                bool any = false;
                foreach (Transform child in pile.transform) any |= child.gameObject.activeSelf;
                pile.enabled = any;
            }
            item.SetParent(storage, false);
            return true;
        }
    }
}
