using UnityEngine;

namespace TrashEmpire
{
    // A negative clock is the empty return trip. The sold load is already removed.
    internal sealed class ScrapHauler
    {
        readonly Playground yard;
        readonly ShiftModel model;
        readonly SalvagePlan plan;
        Workshop State=>yard.State;
        public int Count=>State.metalQueue?.Count ?? 0;
        public float Time=>State.haulSeconds;
        public Vector3 Press=>plan.Yard(-8,5);
        public Vector3 Furnace=>plan.Yard(8,5);
        public Vector3 Bend=>plan.Yard(11,5);
        public Vector3 Sale=>plan.Yard(11,-6.4f);
        float Travel(Vector3 a,Vector3 b)=>Vector3.Distance(a,b)/plan.haulerSpeed;
        public float Arrival=>Travel(Press,Furnace);
        public float Ready=>Arrival+plan.meltSeconds;
        float Corner=>Ready+Travel(Furnace,Bend);
        public float Unload=>Corner+Travel(Bend,Sale);
        public float Duration=>Unload+plan.haulerUnloadSeconds;
        float Return=>Unload-plan.meltSeconds;
        public bool Loaded=>Count>0 && Time>=0;
        public bool Smelting=>Loaded && Time>=Arrival && Time<Ready;

        public ScrapHauler(Playground yard,ShiftModel model)
        {
            this.yard=yard;
            this.model=model;
            plan=model.Config.salvage;
        }

        public bool Hire()
        {
            if(!State.salvageOpen || State.haulerHired || model.Cash<plan.haulerCost) return false;
            model.Pay(plan.haulerCost);
            State.haulerHired=true;
            model.ParkChanged();
            return true;
        }

        public void Enqueue()
        {
            // Zero is ordinary scrap. A frame reserves its one-based bay until sale.
            State.metalQueue??=new();
            State.metalQueue.Add(State.pendingFrame ? (State.carriedSection-1)/4+1 : 0);
            State.pendingFrame=false;
            State.scrapStep=0;
        }

        public void Tick(float dt)
        {
            if(!State.haulerHired) return;
            State.haulSeconds+=dt;
            while(Count>0 && Time>=Duration){
                int bay=State.metalQueue[0];
                State.metalQueue.RemoveAt(0);
                State.haulSeconds-=Duration+Return;
                if(bay!=0){ State.vehicles++; State.requests.Record(RequestKind.Cars); }
                model.ContractIncome(plan.metalReward);
            }
            if(Count==0 && Time>0) State.haulSeconds=0;
        }

        public Vector3 Position()
        {
            float t=Time<0 ? -Time : Time;
            if(t<=Arrival) return Vector3.MoveTowards(Press,Furnace,t*plan.haulerSpeed);
            if(Time<0) t+=plan.meltSeconds;
            if(t<=Ready) return Furnace;
            if(t<=Corner) return Vector3.MoveTowards(Furnace,Bend,(t-Ready)*plan.haulerSpeed);
            return Vector3.MoveTowards(Bend,Sale,(t-Corner)*plan.haulerSpeed);
        }
    }
}
