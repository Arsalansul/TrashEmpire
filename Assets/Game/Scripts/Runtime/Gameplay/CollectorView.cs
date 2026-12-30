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
                    MobileShadows.SkipSmallItem(item);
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
        MeshFilter carried;
        MeshRenderer carriedRenderer;
        GameObject source;

        internal static GameObject SalvageSource(Workshop state,CityShift scene)
        {
            var p=scene.config.salvage;
            int index=state.carriedSection-1;
            return state.scrapStep switch
            {
                1 => p.tires,
                2 => scene.wreckParts[index>=0 && index<scene.wreckParts.Length ? index : state.pendingFrame ? 3 : 1],
                3 => p.compacted,
                4 => p.ingots,
                5 => p.electronics,
                _ => null
            };
        }

        public void SetSalvage(Workshop state,CityShift scene)
        {
            var next=SalvageSource(state,scene);
            if (next==source) return;
            source=next;
            motion.CarryingSalvage=next!=null;
            if (!next)
            {
                if (carried) carried.gameObject.SetActive(false);
                return;
            }
            // Reuse the original mesh without copying the wreck's collision or static flags.
            if (!carried)
            {
                var go=new GameObject("Carried salvage");
                go.transform.SetParent(motion.Chest,false);
                carried=go.AddComponent<MeshFilter>();
                carriedRenderer=go.AddComponent<MeshRenderer>();
            }
            carried.sharedMesh=next.GetComponent<MeshFilter>().sharedMesh;
            carriedRenderer.sharedMaterial=next.GetComponent<MeshRenderer>().sharedMaterial;
            var bounds=carried.sharedMesh.bounds;
            var t=carried.transform;
            t.localRotation=bounds.size.z>bounds.size.x ? Quaternion.Euler(0,90,0) : Quaternion.identity;
            float scale=config.salvage.carryWidth/Mathf.Max(.01f,bounds.size.x,bounds.size.y,bounds.size.z);
            t.localScale=Vector3.one*scale;
            t.localPosition=config.salvage.carryOffset-t.localRotation*(bounds.center*scale);
            carried.gameObject.SetActive(true);
            motion.Pickup();
        }

        public void Repair(float seconds,bool processing=false)
        {
            motion.Repair(seconds);
            bool show=seconds<=0 && !processing;
            if (carried && source && carried.gameObject.activeSelf!=show)
                carried.gameObject.SetActive(show);
        }

        public void SetLoad(int count, int capacity, Cargo cargo = Cargo.Bottle)
        {
            motion.Burden = count / (float)capacity;
            for (int i=0;i<templates.Length;i++)
                Draw(i,i==(int)cargo ? count : 0,0,capacity>singleCapacity);
        }
    }
}
