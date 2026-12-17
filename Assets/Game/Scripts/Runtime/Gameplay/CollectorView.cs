using UnityEngine;

namespace TrashEmpire
{
    internal sealed class CollectorView
    {
        readonly CrewMotion motion;
        readonly Transform[] bottles, products, glass;

        public CollectorView(Transform actor, Transform bottle, int capacity, ShiftConfig config, Transform product = null)
        {
            motion = actor.GetComponent<CrewMotion>();
            motion.Initialize(config.motion);
            bottles = new Transform[capacity];
            if (product) { products = new Transform[capacity]; glass = new Transform[capacity]; }
            for (int i = 0; i < capacity; i++)
            {
                var item = Object.Instantiate(bottle, motion.Load);
                item.localPosition = Vector3.up * (i * config.stackSpacing);
                item.localRotation = Quaternion.Euler(0, 0, 90);
                item.gameObject.SetActive(false);
                bottles[i] = item;
                if (!product) continue;
                glass[i] = Object.Instantiate(config.park.glass, motion.Load);
                glass[i].localPosition = item.localPosition;
                glass[i].gameObject.SetActive(false);
                products[i] = Object.Instantiate(product, motion.Load);
                products[i].localPosition = item.localPosition;
                products[i].gameObject.SetActive(false);
            }
        }

        public void Pickup() => motion.Pickup();

        public void SetLoad(int count, int capacity, bool processed = false, bool isGlass = false)
        {
            motion.Burden = count / (float)capacity;
            for (int i = 0; i < bottles.Length; i++)
            {
                bottles[i].gameObject.SetActive(!processed && !isGlass && i < count);
                if (glass != null) glass[i].gameObject.SetActive(isGlass && i < count);
                if (products != null) products[i].gameObject.SetActive(processed && i < count);
            }
        }
    }
}
