using UnityEngine;

namespace TrashEmpire
{
    internal sealed class CollectorView : IAssistantView
    {
        readonly CrewMotion motion;
        readonly Transform[][] stacks;
        Cargo shown;

        public CollectorView(Transform actor, Transform bottle, int capacity, ShiftConfig config, Transform product = null)
        {
            motion = actor.GetComponent<CrewMotion>();
            motion.Initialize(config.motion);
            var p = config.playground;
            var templates = product ? new[] { bottle, product, config.park.glass, p.cardboard, p.block, p.bale, config.factory.sortedGlass, config.factory.crate } : new[] { bottle };
            stacks = new Transform[templates.Length][];
            for (int k = 0; k < templates.Length; k++)
            {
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
        {
            motion.Burden = count / (float)capacity;
            if (shown != cargo)
                foreach (var item in stacks[(int)shown]) item.gameObject.SetActive(false);
            shown = cargo;
            var stack = stacks[(int)cargo];
            for (int i = 0; i < stack.Length; i++) stack[i].gameObject.SetActive(i < count);
        }
    }
}
