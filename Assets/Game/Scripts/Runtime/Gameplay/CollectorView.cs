using UnityEngine;

namespace TrashEmpire
{
    internal sealed class CollectorView
    {
        readonly CrewMotion motion;
        readonly Transform[] bottles;

        public CollectorView(Transform actor, Transform bottle, int capacity, ShiftConfig config)
        {
            motion = actor.gameObject.AddComponent<CrewMotion>();
            motion.Settings = config.motion;
            bottles = new Transform[capacity];
            for (int i = 0; i < capacity; i++)
            {
                var item = Object.Instantiate(bottle, motion.Load);
                item.localPosition = Vector3.up * (i * config.stackSpacing);
                item.localRotation = Quaternion.Euler(0, 0, 90);
                item.gameObject.SetActive(false);
                bottles[i] = item;
            }
        }

        public void Pickup() => motion.Pickup();

        public void SetLoad(int count, int capacity)
        {
            motion.Burden = count / (float)capacity;
            for (int i = 0; i < bottles.Length; i++)
                bottles[i].gameObject.SetActive(i < count);
        }
    }
}
