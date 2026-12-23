using UnityEngine;

namespace TrashEmpire
{
    // The camera is high above the city. Use ground distance from the controlled actor
    // for gain and project the bearing onto a unit semicircle around the camera listener.
    internal sealed class WorldAudio : System.IDisposable
    {
        sealed class Voice
        {
            readonly WorldLoop settings;
            readonly AudioSource source;
            float level;

            public Voice(Transform parent, string name, WorldLoop settings)
            {
                this.settings = settings;
                var obj = new GameObject(name);
                obj.transform.SetParent(parent,false);
                source = obj.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 1;
                source.dopplerLevel = 0;
                source.minDistance = 2; // Unit sphere stays inside the flat part of Unity's rolloff.
                source.volume = 0;
            }

            public void Update(WorldAudio mix, Vector3 point, bool active, float power = 1, float pitch = 1)
            {
                Vector3 delta = point - mix.origin;
                delta.y = 0;
                float distance = delta.magnitude;
                float target = active && settings.clip ? settings.Gain(distance)*power : 0;
                if (level == 0 && target == 0) return;
                level = Mathf.MoveTowards(level,target,mix.step*settings.volume);
                if (level <= 0 || !settings.clip || settings.volume <= 0)
                {
                    level = 0;
                    source.Stop();
                    source.volume = 0;
                    source.clip = null;
                    return;
                }
                float pan = Pan(delta,mix.right,settings.near,mix.plan.stereoWidth);
                source.transform.localPosition = new Vector3(pan,0,Mathf.Sqrt(1-pan*pan));
                source.volume = level * mix.master;
                source.pitch = pitch;
                if (source.clip == settings.clip) return;
                source.clip = settings.clip;
                source.Play();
            }
        }

        internal static float Pan(Vector3 delta, Vector3 right, float near, float width)
        {
            float scale = Mathf.Max(near,delta.magnitude);
            return scale > 0 ? Mathf.Clamp(Vector3.Dot(delta,right)/scale,-1,1)*width : 0;
        }

        readonly Transform root;
        readonly WorldAudioPlan plan;
        readonly ShiftModel model;
        readonly CityShift city;
        readonly Playground yard;
        readonly DeliverySession delivery;
        readonly FactorySession factory;
        readonly ParkSession park;
        readonly Voice crusher, conveyor, press, sorter, molder, loader, truck, fountain;
        Vector3 origin, right, lastLoader;
        float step, master;

        [VContainer.Inject]
        public WorldAudio(Camera camera, ShiftModel model, CityShift city, Playground yard,
            DeliverySession delivery, FactorySession factory, ParkSession park)
        {
            this.model = model;
            this.city = city;
            this.yard = yard;
            this.delivery = delivery;
            this.factory = factory;
            this.park = park;
            plan = model.Config.audio.world;
            root = new GameObject("World audio").transform;
            root.SetParent(camera.transform,false);
            crusher = new(root,"Crusher",plan.crusher);
            conveyor = new(root,"Conveyor",plan.conveyor);
            press = new(root,"Press",plan.press);
            sorter = new(root,"Sorter",plan.sorter);
            molder = new(root,"Molder",plan.molder);
            loader = new(root,"Loader",plan.loader);
            truck = new(root,"Truck",plan.truck);
            fountain = new(root,"Fountain",plan.fountain);
        }

        public bool CanHearPress()
        {
            var delta = yard.PressView.position - (delivery.Driving ? delivery.Position : city.worker.position);
            delta.y = 0;
            return plan.volume > 0 && plan.press.Gain(delta.magnitude) > 0;
        }

        public void Tick(bool playing)
        {
            master = model.EffectsGain * model.Config.audio.effectsVolume * plan.volume;
            playing &= master > 0;
            step = plan.fadeSeconds > 0 ? Time.unscaledDeltaTime / plan.fadeSeconds : 1;
            origin = delivery.Driving ? delivery.Position : city.worker.position;
            right = Vector3.ProjectOnPlane(root.right,Vector3.up).normalized;
            bool line = playing && model.Operational(0) && model.Has(Upgrade.Crusher);
            crusher.Update(this,city.crusher,line && model.Line.Running);
            var belt = Vector3.Lerp(city.crusher,city.sale,Mathf.Clamp01(model.DeliveryProgress));
            conveyor.Update(this,belt,line && model.DeliveryProgress > 0);
            bool workshop = playing && yard.Active && model.Operational(2);
            press.Update(this,yard.PressView.position,workshop && yard.Built && yard.State.remaining > 0);
            var position = yard.TruckView.position;
            loader.Update(this,position,workshop && yard.Hired && position != lastLoader);
            lastLoader = position;
            bool industry = playing && factory.Open && factory.Sorting && model.Operational(4);
            sorter.Update(this,factory.SorterView.position,industry && factory.State.sortElapsed > 0);
            molder.Update(this,factory.MoldView.position,industry && factory.Molding && factory.State.moldElapsed > 0);
            fountain.Update(this,park.FountainView.position,playing && park.FountainView.gameObject.activeInHierarchy && park.Running);
            float speed = delivery.SpeedRatio;
            truck.Update(this,delivery.Position,playing && delivery.Driving,
                Mathf.Lerp(plan.truckIdleVolume,1,speed),Mathf.Lerp(plan.truckIdlePitch,plan.truckFullPitch,speed));
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
