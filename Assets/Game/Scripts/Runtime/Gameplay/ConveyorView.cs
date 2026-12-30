using UnityEngine;

namespace TrashEmpire
{
    public sealed class ConveyorView : MonoBehaviour
    {
        public Vector3 start = new(-15, .97f, -13.65f);
        public Vector3 end = new(-15, .97f, -10.1f);
        public Vector3 pickup = new(-12.55f, 0, -11.65f);
        public Vector3 deliveryStart = new(-12, .42f, -11.48f);
        public Vector3 deliveryEnd = new(-1.55f, .42f, -11.48f);
        public float outputHeight = .16f;
        public Vector3 spacing = new(.61f, .32f, .5f);
        [Min(1)] public int columns = 3;
        [Min(1)] public int rows = 3;

        Stock belt, goods;
        ProductionLine line;

        internal void Initialize(ProductionLine production, Transform bottle)
        {
            line = production;
            belt = new Stock(transform, bottle, line.Recipe.inputCapacity);
            goods = new Stock(transform, line.Recipe.product, line.Capacity);
        }

        internal void Draw(float deliveryProgress)
        {
            belt.Resize(line.Input);
            goods.Resize(line.Output);
            var head = Vector3.Lerp(start, end, line.Progress);
            for (int i = 0; i < line.Input; i++)
            {
                // Keep the centre lane clear for the bottle being processed.
                int side = i % 2 == 0 ? 1 : -1;
                var queue = start + new Vector3(side * spacing.x, 0, (i - 1) / 2 * spacing.z);
                belt.Items[i].localPosition = i == 0 ? head : queue;
            }
            for (int i = 0; i < line.Output; i++)
                goods.Items[i].localPosition = i == 0 && deliveryProgress > 0
                    ? Vector3.Lerp(deliveryStart, deliveryEnd, deliveryProgress)
                    : pickup + Slot(i) + Vector3.up * outputHeight;
        }

        Vector3 Slot(int i) => new(
            (i % columns - (columns - 1) * .5f) * spacing.x,
            i / (columns * rows) * spacing.y,
            (i / columns % rows - (rows - 1) * .5f) * spacing.z);

        sealed class Stock
        {
            readonly ScenePool<Transform> pool;
            readonly Transform parent;
            public readonly Transform[] Items;

            public Stock(Transform parent, Transform prefab, int capacity)
            {
                this.parent = parent;
                Items = new Transform[capacity];
                for (int i = 0; i < capacity; i++) Items[i] = Instantiate(prefab, parent);
                foreach (var item in Items) MobileShadows.SkipSmallItem(item);
                pool = new ScenePool<Transform>(Items);
                foreach (var item in Items) pool.Return(item);
            }

            public void Resize(int size)
            {
                while (pool.Active > size) pool.Return(Items[pool.Active - 1]);
                while (pool.Active < size) Items[pool.Active] = pool.Rent(parent, Vector3.zero);
            }
        }
    }
}
