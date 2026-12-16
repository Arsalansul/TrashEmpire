using UnityEngine;

namespace TrashEmpire
{
    internal sealed class BottleField
    {
        readonly Transform[] items;
        readonly Transform[] bins;
        readonly ScenePool<Transform> pool;
        bool original = true;
        public Transform Reserved { get; private set; }

        public BottleField(Transform[] items, Transform[] bins)
        {
            if (bins.Length == 0) throw new System.ArgumentException("Missing supply bins.", nameof(bins));
            this.items = items;
            this.bins = bins;
            pool = new ScenePool<Transform>(items);
        }

        public Transform Nearest(Vector3 position, float radius = float.PositiveInfinity)
        {
            Transform closest = null;
            float best = radius * radius;
            foreach (var item in items)
            {
                if (item == Reserved || !item.gameObject.activeSelf) continue;
                var delta = position - item.position;
                float distance = delta.x * delta.x + delta.z * delta.z;
                if (distance >= best) continue;
                closest = item;
                best = distance;
            }
            return closest;
        }

        public Transform Reserve(Vector3 position) => Reserved = Nearest(position);

        public bool Take(Transform item)
        {
            if (item == Reserved) Reserved = null;
            pool.Return(item);
            if (original && item.parent.TryGetComponent<MeshRenderer>(out var pile))
            {
                bool any = false;
                foreach (Transform child in pile.transform) any |= child.gameObject.activeSelf;
                pile.enabled = any;
            }
            bool fromStreet = original;
            if (pool.Active == 0) Restock();
            return fromStreet;
        }

        void Restock()
        {
            original = false;
            int count = pool.Available;
            for (int i = 0; i < count; i++)
            {
                int slot = i / bins.Length;
                var position = new Vector3((slot % 5 - 2) * .34f, 0, (slot / 5) * .42f - .21f);
                pool.Rent(bins[i % bins.Length], position);
            }
        }
    }
}
