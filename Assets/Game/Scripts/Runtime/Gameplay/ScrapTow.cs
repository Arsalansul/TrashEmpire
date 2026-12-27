using UnityEngine;

namespace TrashEmpire
{
    // Travel is cosmetic. Only a completed drop changes the saved section mask.
    internal sealed class ScrapTow
    {
        readonly CityShift city;
        readonly SalvageSession session;
        readonly SalvagePlan plan;
        readonly Transform truck, load;
        readonly MeshFilter[] panels=new MeshFilter[4];
        readonly Vector3 home;
        readonly Quaternion parked;
        readonly Collider collider;
        readonly Vector3[] route=new Vector3[12];
        int stop, bay=-1;
        float elapsed;
        Quaternion unloadRotation, trailerRotation, carRotation;

        public ScrapTow(CityShift city,SalvageSession session)
        {
            this.city=city;
            this.session=session;
            plan=city.config.salvage;
            truck=city.salvageTow;
            home=truck.position;
            parked=truck.rotation;
            collider=truck.GetComponent<Collider>();
            load=new GameObject("Towed wreck").transform;
            load.SetParent(city.transform,false);
            load.gameObject.SetActive(false);
            for(int i=0;i<panels.Length;i++){
                var go=new GameObject("Section "+i,typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(load,false);
                panels[i]=go.GetComponent<MeshFilter>();
                go.GetComponent<MeshRenderer>().sharedMaterial=truck.GetComponent<MeshRenderer>().sharedMaterial;
            }
        }

        void Dispatch(int index)
        {
            bay=index;
            stop=0;
            collider.enabled=false;
            float lane=plan.towLane, turn=plan.turnX, pickup=plan.pickupX;
            float x=(bay-1)*plan.spacing;
            route[0]=plan.Yard(3,lane);
            route[1]=plan.Yard(turn,lane);
            route[2]=plan.Yard(turn,-1);
            route[3]=plan.Yard(pickup,-1);
            route[4]=plan.Yard(pickup-2,0);
            route[5]=plan.Yard(pickup,1);
            route[6]=plan.Yard(turn,0);
            route[7]=plan.Yard(turn,lane);
            route[8]=plan.Yard(x,lane);
            route[9]=plan.Yard(3,lane);
            route[10]=plan.Yard(4,-6);
            route[11]=home;
        }

        void Hook()
        {
            for(int i=0;i<panels.Length;i++)
                panels[i].sharedMesh=city.wreckParts[bay*4+i].GetComponent<MeshFilter>().sharedMesh;
            load.position=truck.position-truck.forward*plan.towDistance;
            load.rotation=truck.rotation;
            load.gameObject.SetActive(true);
        }

        void Unload(float dt)
        {
            var slot=city.wreckParts[bay*4].transform;
            var clearance=city.worker.position-slot.position;
            clearance.y=0;
            if(clearance.sqrMagnitude<plan.bayClearance*plan.bayClearance) return;
            elapsed+=dt;
            float t=Mathf.Clamp01(elapsed/plan.unloadSeconds);
            var toward=slot.position-truck.position;
            var aligned=Quaternion.LookRotation(toward);
            float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.78f,t));
            truck.rotation=Quaternion.Slerp(unloadRotation,aligned,turn);
            var hitch=Quaternion.Slerp(trailerRotation,aligned,turn);
            float lower=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,1,t));
            var lifted=truck.position+hitch*Vector3.forward*plan.towDistance+
                Vector3.up*(.21f+plan.liftHeight*.34f*Mathf.Sin(t*Mathf.PI));
            load.SetPositionAndRotation(Vector3.Lerp(lifted,slot.position,lower),
                Quaternion.Slerp(Quaternion.Slerp(carRotation,aligned*Quaternion.Euler(7,0,0),turn),slot.rotation,lower));
            if(t>=1 && session.Deliver(bay)) load.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if(bay<0){
                int next=session.RequestedBay;
                if(next<0) return;
                Dispatch(next);
            }
            if(stop==9 && load.gameObject.activeSelf){
                Unload(dt);
                return;
            }
            if(stop==route.Length){
                truck.rotation=Quaternion.RotateTowards(truck.rotation,parked,dt*plan.towTurnSpeed);
                if(truck.rotation!=parked || (city.worker.position-home).sqrMagnitude<9) return;
                collider.enabled=true;
                bay=-1;
                return;
            }
            var delta=route[stop]-truck.position;
            if(delta.sqrMagnitude>.001f)
                truck.rotation=Quaternion.RotateTowards(truck.rotation,Quaternion.LookRotation(-delta),dt*plan.towTurnSpeed);
            truck.position=Vector3.MoveTowards(truck.position,route[stop],dt*plan.towSpeed);
            if(load.gameObject.activeSelf){
                // Pivot at the rear of the truck so the front axle stays under the boom in turns.
                float hitchLength=Mathf.Min(2.48f,plan.towDistance*.6f);
                var hitch=truck.position+truck.forward*hitchLength;
                var behind=Vector3.ProjectOnPlane(load.position-hitch,Vector3.up);
                var axis=Vector3.RotateTowards(truck.forward,behind.normalized,Mathf.PI*.27f,0);
                load.SetPositionAndRotation(hitch+axis*(plan.towDistance-hitchLength)+Vector3.up*.21f,
                    Quaternion.LookRotation(axis)*Quaternion.Euler(7,0,0));
            }
            if(truck.position!=route[stop]) return;
            stop++;
            if(stop==6) Hook();
            if(stop==9){
                elapsed=0;
                unloadRotation=truck.rotation;
                carRotation=load.rotation;
                trailerRotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(load.position-truck.position,Vector3.up));
            }
        }
    }
}
