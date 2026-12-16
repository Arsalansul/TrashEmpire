using UnityEngine;

namespace TrashEmpire
{
    internal sealed class BottleField
    {
        readonly Transform[] items;
        readonly Transform[] bins;
        int remaining;
        bool original = true;
        public Transform Reserved { get; private set; }

        public BottleField(Transform[] items, Transform[] bins)
        {
            this.items = items;
            this.bins = bins;
            remaining = items.Length;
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
            item.gameObject.SetActive(false);
            if (original && item.parent.TryGetComponent<MeshRenderer>(out var pile))
            {
                bool any = false;
                foreach (Transform child in pile.transform) any |= child.gameObject.activeSelf;
                pile.enabled = any;
            }
            bool fromStreet = original;
            if (--remaining == 0) Restock();
            return fromStreet;
        }

        void Restock()
        {
            original = false;
            remaining = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                items[i].SetParent(bins[i % bins.Length]);
                int slot = i / bins.Length;
                items[i].localPosition = new Vector3((slot % 5 - 2) * .34f, 0, slot < 5 ? -.21f : .21f);
                items[i].gameObject.SetActive(true);
            }
        }
    }
}
