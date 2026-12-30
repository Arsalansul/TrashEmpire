using UnityEngine;
using UnityEngine.Rendering;

namespace TrashEmpire
{
    internal sealed class SalvageAnimation
    {
        readonly SalvageSession session;
        readonly CityShift city;
        readonly Playground yard;
        readonly IGameAudio audio;
        readonly SalvagePlan plan;
        readonly Transform ram, cargo;
        readonly MeshFilter mesh;
        readonly MeshRenderer renderer;
        readonly ScrapTow tow;
        Transform[] sparks, smoke;
        Transform removed, tug, bale, bars;
        bool smelting;
        bool active, impact;
        float smokeTime;
        Vector3 offset;

        public SalvageAnimation(SalvageSession session,CityShift city,Playground yard,IGameAudio audio)
        {
            this.session=session;
            this.city=city;
            this.audio=audio;
            this.yard=yard;
            plan=city.config.salvage;
            ram=Object.Instantiate(plan.ram.transform,city.salvagePress,false);
            tow=new ScrapTow(city,session);
            cargo=new GameObject("Scrapyard transfer",typeof(MeshFilter),typeof(MeshRenderer)).transform;
            cargo.SetParent(city.transform,false);
            mesh=cargo.GetComponent<MeshFilter>();
            renderer=cargo.GetComponent<MeshRenderer>();
            cargo.gameObject.SetActive(false);
        }

        Transform[] Pool(GameObject source,int count)
        {
            var pool=new Transform[count];
            for(int i=0;i<count;i++){
                var item=Object.Instantiate(source,city.transform,false);
                item.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                item.SetActive(false);
                pool[i]=item.transform;
            }
            return pool;
        }

        void Show(GameObject source)
        {
            mesh.sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
            renderer.sharedMaterial=source.GetComponent<MeshRenderer>().sharedMaterial;
            offset=mesh.sharedMesh.bounds.center;
            cargo.gameObject.SetActive(true);
        }

        static float Ease(float t,float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,t));

        void Begin()
        {
            active=true;
            impact=false;
            sparks??=Pool(plan.spark,plan.sparks);
            if(session.Stripping){
                removed=(session.Aircraft?city.airParts:city.wreckParts)[session.Section].transform;
                Show(removed.gameObject);
                removed.gameObject.SetActive(false);
                audio.Play(Sound.Repair);
            } else {
                Show(CollectorView.SalvageSource(yard.State,city));
                audio.Play(session.Unloading?Sound.Install:session.Crushing?Sound.PressFeed:Sound.Crusher);
            }
        }

        void End()
        {
            active=false;
            removed=null;
            cargo.gameObject.SetActive(false);
            ram.localPosition=Vector3.zero;
            foreach(var spark in sparks) spark.gameObject.SetActive(false);
            audio.Play(Sound.Product);
        }

        void DrawHauler(float dt)
        {
            if(!yard.State.haulerHired || !session.Inside || session.AtAirport) return;
            var route=session.Hauler;
            if(!tug){
                tug=Object.Instantiate(plan.airportTug,route.Press,Quaternion.identity,city.transform).transform;
                ContactShadows.Vehicle(tug);
                bale=Load(plan.compacted);
                bars=Load(plan.ingots);
            }
            var position=route.Position();
            var delta=position-tug.position;
            if(delta.sqrMagnitude>.00001f)
                tug.rotation=Quaternion.RotateTowards(tug.rotation,Quaternion.LookRotation(delta),plan.towTurnSpeed*dt);
            tug.position=position;
            bool toFurnace=route.Loaded && route.Time<route.Arrival;
            bool toSale=route.Loaded && route.Time>=route.Ready;
            if(bale.gameObject.activeSelf!=toFurnace) bale.gameObject.SetActive(toFurnace);
            if(bars.gameObject.activeSelf!=toSale) bars.gameObject.SetActive(toSale);
            if(route.Smelting && !smelting){
                smoke??=Pool(plan.smoke,plan.smokePuffs);
                smokeTime=plan.smokeSeconds;
                audio.Play(Sound.Crusher);
            }
            smelting=route.Smelting;
        }

        Transform Load(GameObject prefab)
        {
            var item=Object.Instantiate(prefab.transform,tug,false);
            var bounds=item.GetComponent<MeshFilter>().sharedMesh.bounds;
            float scale=plan.carryWidth/Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
            item.localScale=Vector3.one*scale;
            item.localPosition=new Vector3(0,1.17f,-.61f)-bounds.center*scale;
            return item;
        }

        public void Tick(float dt)
        {
            if(!yard.State.salvageOpen) return;
            tow.Tick(dt);
            DrawHauler(dt);
            if(smokeTime>0) Plume(dt);
            if(!session.Busy){
                if(active) End();
                return;
            }
            if(!active) Begin();
            var t=session.Progress;
            var hand=city.worker.TransformPoint(plan.carryOffset)+Vector3.up*.72f;
            if(session.Unloading){
                var end=plan.Air(12,1)+Vector3.up;
                var at=Vector3.Lerp(hand,end,Ease(t,0,1))+Vector3.up*Mathf.Sin(Mathf.PI*t);
                cargo.rotation=Quaternion.identity;
                cargo.localScale=Vector3.one*(plan.carryWidth/MaxSize()*(1-Ease(t,.63f,1)));
                cargo.position=at-Vector3.Scale(offset,cargo.localScale);
                return;
            }
            var station=session.Stripping ? removed.TransformPoint(offset) :
                session.Crushing ? city.salvagePress.position+new Vector3(0,.93f,-1.79f) :
                city.salvageFurnace.position+new Vector3(-.4f,1,-2.56f);
            float width=plan.carryWidth;
            Vector3 center;
            float squash=1;
            if(session.Stripping){
                // The preview follows the same mesh pivot as the real section.
                float fly=Ease(t,.46f,1);
                var destination=session.Aircraft ? session.Target+Vector3.up*.48f : hand;
                center=Vector3.Lerp(station,destination,fly)+Vector3.up*(plan.liftHeight*Mathf.Sin(fly*Mathf.PI));
                cargo.rotation=Quaternion.Slerp(removed.rotation,city.worker.rotation,fly);
                width=Mathf.Lerp(MaxSize(),plan.carryWidth,fly);
                Burst(session.Aircraft ? Vector3.Lerp(session.Target,station,.35f)+Vector3.up : station,Mathf.Repeat(t*2,1),t<.67f);
            } else {
                float feed=Ease(t,0,.28f), depart=Ease(t,.76f,1);
                float travel=feed-depart;
                if(session.Crushing && yard.State.haulerHired){
                    hand=session.Hauler.Press+Vector3.up;
                    if(t<.5f) hand=city.worker.TransformPoint(plan.carryOffset)+Vector3.up*.72f;
                }
                center=Vector3.Lerp(hand,station,travel)+Vector3.up*(Mathf.Sin(travel*Mathf.PI)*.65f);
                cargo.rotation=Quaternion.Slerp(city.worker.rotation,Quaternion.identity,travel);
                width=Mathf.Lerp(plan.carryWidth,plan.processWidth,travel);
                if(session.Crushing){
                    float press=Ease(t,.3f,.52f)-Ease(t,.59f,.77f);
                    ram.localPosition=Vector3.down*(press*plan.ramStroke);
                    squash=1-.74f*press;
                } else if(!impact) width*=1-.91f*Ease(t,.29f,.56f);
                if(!impact && t>=.55f){
                    impact=true;
                    Show(session.Crushing?plan.compacted:plan.ingots);
                    audio.Play(Sound.PressReady);
                    if(!session.Crushing){
                        smoke??=Pool(plan.smoke,plan.smokePuffs);
                        smokeTime=plan.smokeSeconds;
                    }
                }
                Burst(station+Vector3.back*.65f,Mathf.InverseLerp(.45f,.88f,t),t>.45f && t<.88f);
            }
            cargo.localScale=new Vector3(1,squash,1)*(width/MaxSize());
            cargo.position=center-cargo.rotation*Vector3.Scale(offset,cargo.localScale);
        }

        float MaxSize(){
            var size=mesh.sharedMesh.bounds.size;
            return Mathf.Max(.01f,Mathf.Max(size.x,Mathf.Max(size.y,size.z)));
        }

        void Burst(Vector3 point,float t,bool visible)
        {
            for(int i=0;i<sparks.Length;i++){
                var item=sparks[i];
                if(item.gameObject.activeSelf!=visible) item.gameObject.SetActive(visible);
                if(!visible) continue;
                float a=i*2.4f;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                item.position=point+dir*(plan.sparkRadius*t)+Vector3.up*(4*t*(1-t)*(.5f+i%4*.22f));
                item.rotation=Quaternion.FromToRotation(Vector3.up,dir+Vector3.up*(1-2*t));
                item.localScale=new Vector3(.075f,.32f,.075f)*(1-t);
            }
        }

        void Plume(float dt)
        {
            smokeTime=Mathf.Max(0,smokeTime-dt);
            for(int i=0;i<smoke.Length;i++){
                float t=(1-smokeTime/plan.smokeSeconds)*1.5f-.5f*i/smoke.Length;
                var puff=smoke[i];
                bool show=t>0 && t<1;
                if(puff.gameObject.activeSelf!=show) puff.gameObject.SetActive(show);
                if(!show) continue;
                puff.position=city.salvageFurnace.position+new Vector3(1.97f+t*t*1.5f,7+t*plan.smokeRise,.83f+.3f*Mathf.Sin(i));
                puff.localScale=Vector3.one*(1.24f*Mathf.Sin(t*Mathf.PI));
            }
        }
    }
}
