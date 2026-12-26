using System.Collections.Generic;
using UnityEngine;

namespace TrashEmpire
{
    internal sealed class CollectorView : IAssistantView
    {
        readonly CrewMotion motion;
        readonly ShiftConfig config;
        readonly int singleCapacity;
        readonly Transform[] templates;
        readonly List<Transform>[] pools;
        readonly int[] visible;

        public CollectorView(Transform actor, Transform bottle, int capacity, ShiftConfig config, Transform product = null)
        {
            singleCapacity = capacity;
            this.config = config;
            motion = actor.GetComponent<CrewMotion>();
            motion.Initialize(config.motion);
            var p = config.playground;
            templates = product ? new[] { bottle, product, config.park.glass, p.cardboard, p.block, p.bale, config.factory.sortedGlass, config.factory.crate }
                                : new[] { bottle, null, config.park.glass, p.cardboard };
            pools = new List<Transform>[templates.Length];
            visible = new int[templates.Length];
            for (int k=0;k<templates.Length;k++) pools[k] = new List<Transform>(capacity);
        }

        internal static Vector3 Position(int slot, bool twin, ShiftConfig config)
        {
            if (!twin) return Vector3.up * (slot * config.stackSpacing);
            float x = (slot % 2 == 0 ? -.5f : .5f) * config.stackWidth;
            return new Vector3(x, (slot / 2) * config.stackSpacing, 0);
        }

        // Grow each pool only as that cargo is collected. Slot numbering spans all cargo types.
        void Draw(int kind, int count, int start, bool twin)
        {
            var pool = pools[kind];
            for (int i=0;i<count;i++)
            {
                if (i==pool.Count)
                {
                    var item = Object.Instantiate(templates[kind],motion.Load);
                    if (kind==(int)Cargo.Bottle) item.localRotation = Quaternion.Euler(0,0,90);
                    pool.Add(item);
                }
                pool[i].localPosition = Position(start+i,twin,config);
                if (i>=visible[kind]) pool[i].gameObject.SetActive(true);
            }
            for (int i=count;i<visible[kind];i++) pool[i].gameObject.SetActive(false);
            visible[kind] = count;
        }

        public void SetLoad(ShiftModel model)
        {
            motion.Burden = model.VisibleLoad / (float)model.Slots;
            int slot = 0;
            for (int i=0;i<templates.Length;i++)
            {
                var kind = (Cargo)i;
                int fold = kind == Cargo.Cardboard ? model.BoxesPerSlot : 1;
                int count = (model.Amount(kind)+fold-1)/fold;
                Draw(i,count,slot,model.Slots>singleCapacity);
                slot += count;
            }
        }

        public void Pickup() => motion.Pickup();
        public void Repair(float seconds) => motion.Repair(seconds);

        public void SetLoad(int count, int capacity, Cargo cargo = Cargo.Bottle)
        {
            motion.Burden = count / (float)capacity;
            for (int i=0;i<templates.Length;i++)
                Draw(i,i==(int)cargo ? count : 0,0,capacity>singleCapacity);
        }
    }
}
