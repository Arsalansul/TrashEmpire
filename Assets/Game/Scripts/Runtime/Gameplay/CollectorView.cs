using UnityEngine;

namespace TrashEmpire
{
    internal sealed class CollectorView : IAssistantView
    {
        readonly CrewMotion motion;
        readonly Transform[][] stacks;
        Cargo shown;
        int visible;

        public CollectorView(Transform actor, Transform bottle, int capacity, ShiftConfig config, Transform product = null)
        {
            motion = actor.GetComponent<CrewMotion>();
            motion.Initialize(config.motion);
            var p = config.playground;
            var templates = product ? new[] { bottle, product, config.park.glass, p.cardboard, p.block, p.bale, config.factory.sortedGlass, config.factory.crate } : new[] { bottle, null, config.park.glass, p.cardboard };
            stacks = new Transform[templates.Length][];
            for (int k = 0; k < templates.Length; k++)
            {
                if (!templates[k]) continue;
                stacks[k] = new Transform[capacity];
                for (int i = 0; i < capacity; i++)
                {
                    var item = Object.Instantiate(templates[k], motion.Load);
                    item.localPosition = Vector3.up * (i * config.stackSpacing);
                    if (k == 0) item.localRotation = Quaternion.Euler(0, 0, 90);
                    item.gameObject.SetActive(false);
                    stacks[k][i] = item;
                }
            }
        }

        public void Pickup() => motion.Pickup();

        public void SetLoad(int count, int capacity, Cargo cargo = Cargo.Bottle)
            => SetLoad(count,capacity,cargo,count);

        public void SetLoad(int count, int capacity, Cargo cargo, int carried)
        {
            motion.Burden = carried / (float)capacity;
            if (shown != cargo)
                while (visible > 0) stacks[(int)shown][--visible].gameObject.SetActive(false);
            shown = cargo;
            var stack = stacks[(int)cargo];
            count = Mathf.Min(count,stack.Length);
            while (visible < count) stack[visible++].gameObject.SetActive(true);
            while (visible > count) stack[--visible].gameObject.SetActive(false);
        }
    }
}
