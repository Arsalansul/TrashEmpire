using UnityEngine;

namespace TrashEmpire
{
    // One tug serves the apron. Times and the active section survive a save mid-trip.
    internal sealed class AirFreight
    {
        readonly Playground yard;
        readonly SalvagePlan plan;
        public AirFreight(Playground yard,SalvagePlan plan)
        {
            this.yard=yard;
            this.plan=plan;
        }
        Workshop State=>yard.State;
        public bool Pending=>State.airFreightMask!=0;
        public int Section=>State.airFreightSection;
        public float Time=>State.airFreightSeconds;
        public Vector3 Bay=>plan.Air(plan.freightBay.x,plan.freightBay.y);
        public Vector3 Pickup(int section)=>plan.SectionPoint(section);
        Vector3 Bend(int section)
        {
            var p=Pickup(section);
            return section switch {
                0 or 2=>new Vector3(p.x,0,plan.airportCenter.y+plan.freightLane),
                3=>new Vector3(Bay.x,0,p.z),
                _=>new Vector3(p.x,0,Bay.z)
            };
        }
        Vector3 Corner(int section)=>section is 0 or 2 ?
            plan.Air(plan.freightBay.x,plan.freightLane) : Bend(section);
        public float Outbound
        {
            get {
                var a=Corner(Section);
                var b=Bend(Section);
                return (Vector3.Distance(Bay,a)+Vector3.Distance(a,b)+Vector3.Distance(b,Pickup(Section)))/plan.freightSpeed;
            }
        }
        public float Duration=>2*Outbound+2*plan.hoistSeconds;
        public Vector3 Position(float seconds)
        {
            float remaining=Mathf.Max(0,Mathf.Min(seconds,Duration-plan.hoistSeconds-seconds))*plan.freightSpeed;
            var a=Corner(Section);
            var b=Bend(Section);
            float length=Vector3.Distance(Bay,a);
            if(remaining<=length) return Vector3.MoveTowards(Bay,a,remaining);
            remaining-=length;
            length=Vector3.Distance(a,b);
            return remaining<=length ? Vector3.MoveTowards(a,b,remaining) :
                Vector3.MoveTowards(b,Pickup(Section),remaining-length);
        }

        public void Enqueue(int section)
        {
            if(!Pending) State.airFreightSection=section;
            State.airFreightMask|=1<<section;
        }

        public bool Tick(float dt)
        {
            if(!Pending) return false;
            State.airFreightSeconds+=dt;
            bool changed=false;
            while(Pending && Time>=Duration){
                State.airFreightSeconds-=Duration;
                State.airFreightMask&=~(1<<Section);
                changed=true;
                if(!Pending) State.airFreightSeconds=0;
                else for(int i=0;i<6;i++)
                    if((State.airFreightMask&(1<<i))!=0){ State.airFreightSection=i; break; }
            }
            return changed;
        }
    }
}
