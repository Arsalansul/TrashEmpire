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
        readonly CityUpkeep upkeep;
        public bool Vacant(int index) => !original[index];
        public Transform Reserved { get; private set; }

        public BottleField(Transform[] street, Transform[] containers, Transform bottlePrefab, Transform poolParent, ShiftConfig config, CityUpkeep upkeep = null)
        {
            if (street.Length == 0 || containers.Length == 0)
                throw new ArgumentException("Missing street bottles or supply bins.");

            this.upkeep = upkeep;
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
            foreach (var item in items) MobileShadows.SkipSmallItem(item);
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

        public bool Shop(Vector3 position, float radius, out Vector3 shelf)
        {
            foreach (var bin in bins)
            {
                var delta = bin.Position - position;
                delta.y = 0;
                var item = bin.Top;
                if (!item || delta.sqrMagnitude > radius*radius) continue;
                shelf = bin.Position;
                Take(item);
                return true;
            }
            shelf = default;
            return false;
        }

        public Transform Nearest(Vector3 position, float radius = float.PositiveInfinity, bool streetOnly = false, Cargo? kind = Cargo.Bottle)
        {
            Transform closest = null;
            float best = radius * radius;
            for (int i = 0; i < streetCount; i++)
            {
                var item = items[i];
                if ((kind.HasValue && kind != Cargo.Bottle) || !original[i] || !item.gameObject.activeSelf) continue;
                var delta = position - item.position;
                float distance = delta.x * delta.x + delta.z * delta.z;
                if (distance >= best) continue;
                closest = item;
                best = distance;
            }
            return closest || streetOnly || upkeep == null ? closest : upkeep.NearestGround(0,position,radius,kind);
        }

        public Transform Reserve(Vector3 position, float radius = float.PositiveInfinity, Cargo? kind = null) =>
            Reserved = Nearest(position, radius, kind:kind);

        public Cargo Kind(Transform item) => Array.IndexOf(items,item) >= 0 ? Cargo.Bottle : upkeep.Kind(item);

        internal void Release(Transform item)
        {
            if (Reserved == item) Reserved = null;
        }

        public bool Take(Transform item)
        {
            int index = Array.IndexOf(items, item);
            if (index < 0)
            {
                if (upkeep == null || !upkeep.TakeGround(0,item)) throw new ArgumentException("Unknown bottle.",nameof(item));
                Release(item);
                return false;
            }
            pool.Return(item);
            Release(item);
            if (!original[index])
            {
                foreach (var bin in bins)
                    if (bin.Remove(item)) break;
                item.SetParent(storage, false);
                return false;
            }

            original[index] = false;
            item.SetParent(storage, false);
            return true;
        }
    }
}
