using UnityEngine;

namespace TrashEmpire
{
    internal sealed class AirportView
    {
        readonly CityShift city;
        readonly SalvageSession session;
        readonly Playground yard;
        readonly SalvagePlan plan;
        Transform tug, lights, beacon, plane, propeller;
        Transform[] panels;
        Bounds[] bounds;
        float idle, flight;
        bool flying;

        public AirportView(CityShift city,SalvageSession session,Playground yard)
        {
            this.city=city;
            this.session=session;
            this.yard=yard;
            plan=city.config.salvage;
        }

        Transform Spawn(GameObject source,Vector3 at)
            => Object.Instantiate(source,at,Quaternion.identity,city.transform).transform;

        void Prepare()
        {
            if(tug) return;
            tug=Spawn(plan.airportTug,session.Freight.Bay);
            ContactShadows.Vehicle(tug);
            panels=new Transform[city.airParts.Length];
            bounds=new Bounds[panels.Length];
            for(int i=0;i<panels.Length;i++){
                var section=city.airParts[i];
                var item=new GameObject("Freight "+i,typeof(MeshFilter),typeof(MeshRenderer));
                item.SetActive(false);
                item.transform.SetParent(city.transform,false);
                item.GetComponent<MeshFilter>().sharedMesh=section.GetComponent<MeshFilter>().sharedMesh;
                item.GetComponent<MeshRenderer>().sharedMaterial=section.GetComponent<MeshRenderer>().sharedMaterial;
                bounds[i]=item.GetComponent<MeshFilter>().sharedMesh.bounds;
                panels[i]=item.transform;
            }
        }

        void DrawFreight(float dt)
        {
            var route=session.Freight;
            float t=route.Time;
            var pos=route.Pending?route.Position(t):route.Bay;
            var direction=pos-tug.position;
            if(direction.sqrMagnitude>.00001f)
                tug.rotation=Quaternion.RotateTowards(tug.rotation,Quaternion.LookRotation(direction),plan.towTurnSpeed*dt);
            tug.position=pos;
            int mask=yard.State.airFreightMask;
            for(int i=0;i<panels.Length;i++){
                var panel=panels[i];
                bool show=(mask&(1<<i))!=0;
                if(panel.gameObject.activeSelf!=show) panel.gameObject.SetActive(show);
                if(!show) continue;
                var size=bounds[i].size;
                float scale=plan.carryWidth/Mathf.Max(size.x,Mathf.Max(size.y,size.z));
                float lift=i==route.Section ? Mathf.SmoothStep(0,1,(t-route.Outbound)/plan.hoistSeconds) : 0;
                float drop=i==route.Section ? Mathf.SmoothStep(0,1,1-(route.Duration-t)/plan.hoistSeconds) : 0;
                var point=Vector3.Lerp(route.Pickup(i)+Vector3.up*.48f,tug.TransformPoint(0,1.17f,-.61f),lift);
                point=Vector3.Lerp(point,plan.Air(12,-8.35f)+Vector3.up,drop);
                point.y+=plan.liftHeight*Mathf.Sin((lift-drop)*Mathf.PI);
                panel.localScale=Vector3.one*(scale*(1-drop));
                panel.rotation=Quaternion.Slerp(Quaternion.identity,tug.rotation,lift);
                panel.position=point-panel.rotation*(bounds[i].center*panel.localScale.x);
            }
        }

        void OpenRunway()
        {
            if(lights) return;
            lights=Spawn(plan.runwayLights,plan.Air(plan.runwayX,0));
            beacon=Spawn(plan.beacon,plan.Air(12,11)+Vector3.up*9.52f);
            plane=Spawn(plan.servicePlane,plan.Air(plan.runwayX,plan.startZ));
            ContactShadows.Vehicle(plane,true);
            propeller=Object.Instantiate(plan.propeller.transform,plane,false);
            propeller.localPosition=new Vector3(0,1.24f,2.21f);
            plane.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if(!yard.State.airportOpen) return;
            Prepare();
            if(!yard.State.airportRestored){
                if(session.AtAirport) DrawFreight(dt);
                return;
            }
            OpenRunway();
            if(!session.AtAirport){
                if(flying) HideFlight();
                return;
            }
            beacon.Rotate(Vector3.up,plan.beaconRpm*6*dt);
            if(yard.State.aircraftContract) DrawFreight(dt);
            if(plan.repeatFlightSeconds<=0) return;
            if(!flying){
                idle+=dt;
                if(idle<plan.repeatFlightSeconds) return;
                idle=flight=0;
                flying=true;
            }
            flight+=dt;
            ShowFlight(flight);
            if(flight>=plan.rollSeconds+plan.climbSeconds) HideFlight();
        }

        public Vector3 ShowFlight(float time)
        {
            OpenRunway();
            if(!plane.gameObject.activeSelf) plane.gameObject.SetActive(true);
            float roll=Mathf.Clamp01(time/plan.rollSeconds);
            float airborne=Mathf.Max(0,time-plan.rollSeconds);
            float speed=2*(plan.liftZ-plan.startZ)/plan.rollSeconds;
            float z=Mathf.Lerp(plan.startZ,plan.liftZ,roll*roll)+airborne*speed;
            float climb=Mathf.Clamp01(airborne/plan.climbSeconds);
            var position=plan.Air(plan.runwayX,z)+Vector3.up*(plan.climbHeight*climb*climb);
            float pitch=Mathf.Atan2(2*plan.climbHeight*climb/plan.climbSeconds,speed)*Mathf.Rad2Deg;
            plane.SetPositionAndRotation(position,Quaternion.Euler(-pitch,0,0));
            propeller.localRotation=Quaternion.Euler(0,0,time*6*plan.propellerRpm);
            return position;
        }

        public void HideFlight()
        {
            plane.gameObject.SetActive(false);
            flying=false;
        }
    }
}
