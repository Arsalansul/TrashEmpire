using UnityEngine;

namespace TrashEmpire
{
    public sealed class ConveyorView : MonoBehaviour
    {
        public Vector3 start = new(-15, .97f, -13.65f);
        public Vector3 end = new(-15, .97f, -10.1f);
        public Vector3 pickup = new(-12.55f, 0, -11.65f);
        public float outputHeight = .16f;
        public Vector3 spacing = new(.61f, .32f, .5f);
        [Min(1)] public int columns = 3;
        [Min(1)] public int rows = 3;

        Stock belt, goods;
        ProductionLine line;

        internal void Initialize(ProductionLine production, Transform bottle)
        {
            line = production;
            belt = new Stock(transform, bottle, line.Recipe.inputCount);
            goods = new Stock(transform, line.Recipe.product, line.Capacity);
        }

        internal void Draw()
        {
            belt.Resize(line.Input);
            goods.Resize(line.Output);
            float progress = line.Running ? 1 - line.Remaining / line.Recipe.seconds : 0;
            float length = (line.Recipe.inputCount - 1) / columns * spacing.z;
            var pos = Vector3.Lerp(start, end - Vector3.forward * length, progress);
            for (int i = 0; i < line.Input; i++)
            {
                var offset = Slot(i);
                belt.Items[i].localPosition = pos + new Vector3(offset.x, 0, i / columns * spacing.z);
            }
            for (int i = 0; i < line.Output; i++)
                goods.Items[i].localPosition = pickup + Slot(i) + Vector3.up * outputHeight;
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
