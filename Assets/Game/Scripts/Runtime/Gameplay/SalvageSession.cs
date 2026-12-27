using UnityEngine;

namespace TrashEmpire
{
    internal sealed class SalvageSession
    {
        readonly ShiftModel model;
        readonly Playground yard;
        readonly CityShift city;
        readonly SalvagePlan plan;
        Workshop State => yard.State;
        Vector3 Player => city.worker.position;
        public bool Inside => plan.Inside(Player);
        public bool AtAirport => plan.AtAirport(Player);
        public Vector3 Target { get; private set; }
        public string Hint { get; private set; }
        public int Done { get; private set; }
        public int Required { get; private set; }
        public int Price { get; private set; }
        public bool InReach => Hint!=null && (Target-Player).sqrMagnitude<=plan.reach*plan.reach;
        public bool Enabled => InReach && (Price==0 || CanUnlock(job==Job.Fly));

        public bool CanUnlock(bool airport)
        {
            var s=State;
            if (!yard.Finished || s.factory.delivery.Driving) return false;
            return airport
                ? s.salvageOpen && !s.airportOpen && s.scrapStep==0 && s.vehicles>=plan.requiredCars && model.Cash>=plan.flightsCost
                : !s.salvageOpen && s.factory.delivery.completed>=plan.trips && model.Cash>=plan.admission;
        }

        public bool TryAnnounce(out bool airport)
        {
            airport=State.salvageOpen;
            if ((airport ? State.airportAnnounced : State.salvageAnnounced) || !CanUnlock(airport)) return false;
            if (airport) State.airportAnnounced=true;
            else State.salvageAnnounced=true;
            model.ParkChanged();
            return true;
        }

        public bool TryUnlock(bool airport)
        {
            if (!CanUnlock(airport)) return false;
            model.Pay(airport ? plan.flightsCost : plan.admission);
            if (airport) State.airportOpen=true;
            else State.salvageOpen=true;
            Refresh();
            model.ParkChanged();
            return true;
        }
        int part;
        enum Job { Enter, Fly, Remove, Tires, Crush, Melt, Sell, Plane, Hangar, Finish, Complete }
        Job job;

        public SalvageSession(ShiftModel model,Playground yard,CityShift city)
        {
            this.model=model;
            this.yard=yard;
            this.city=city;
            plan=model.Config.salvage;
        }

        public void Refresh()
        {
            if (!city.salvageGate) return;
            var s=State;
            city.salvageGate.SetActive(!s.salvageOpen);
            city.airGate.SetActive(!s.airportOpen);
            for(int i=0;i<city.wreckParts.Length;i++) city.wreckParts[i].SetActive((s.salvageMask & (1<<i))==0);
            for(int i=0;i<city.airParts.Length;i++) city.airParts[i].SetActive((s.planeMask & (1<<i))==0);
        }

        void Set(Job action,string key,Vector3 target)
        {
            job=action;
            Hint=key;
            Target=target;
        }

        public void Guide()
        {
            Hint=null;
            Price=0;
            if (!city.salvageGate || !yard.Finished) return;
            var s=State;
            if (!s.salvageOpen)
            {
                Price=plan.admission;
                Done=s.factory.delivery.completed;
                Required=plan.trips;
                Set(Job.Enter,"scrap.enter",city.salvageGate.transform.position);
                if(!InReach) Hint=null;
                return;
            }
            if(!Inside) return;
            Done=s.vehicles;
            Required=plan.requiredCars;
            if(AtAirport)
            {
                Done=0;
                Required=city.airParts.Length;
                for(int i=0;i<Required;i++) if((s.planeMask & (1<<i))!=0) Done++;
                if(s.airportRestored) Set(Job.Complete,"scrap.done",plan.AirDoor);
                else if(s.scrapStep==5) Set(Job.Hangar,"scrap.hangar",plan.Air(12,-1.6f));
                else if(Done==Required) Set(Job.Finish,"scrap.finish",plan.Air(12,8));
                else
                {
                    part=Done switch {0=>2,1=>Player.x<plan.airportCenter.x-1?0:1,2=>(s.planeMask&1)==0?0:1,3=>3,4=>4,_=>5};
                    var point=part switch {0=>plan.Air(-10,-2),1=>plan.Air(8,-2),2=>plan.Air(-1,-10.8f),
                        3=>plan.Air(-1,10),4=>plan.Air(-1,-6),_=>plan.Air(-1,-1)};
                    Set(Job.Plane,"scrap.plane",point);
                }
                return;
            }
            if (!s.airportOpen && s.scrapStep==0 && (Player-city.airGate.transform.position).sqrMagnitude<plan.reach*plan.reach)
            {
                Price=plan.flightsCost;
                Set(Job.Fly,"scrap.air",city.airGate.transform.position);
                return;
            }
            switch(s.scrapStep)
            {
                case 1:Set(Job.Tires,"scrap.tires",plan.Yard(-9,-4.5f));return;
                case 2:Set(Job.Crush,"scrap.crush",plan.Yard(-8,5));return;
                case 3:Set(Job.Melt,"scrap.melt",plan.Yard(8,5));return;
                case 4:Set(Job.Sell,"scrap.sell",plan.Yard(11,-6.4f));return;
                case 5:Set(Job.Hangar,"scrap.hangar",plan.AirDoor);return;
            }
            float best=float.MaxValue;
            for(int i=0;i<3;i++)
            {
                int index=i*4;
                while(index<i*4+4 && (s.salvageMask&(1<<index))!=0) index++;
                if(index==i*4+4) continue;
                var point=plan.Yard((i-1)*plan.spacing,Player.z>plan.salvageCenter.y?2.5f:-2.5f);
                float distance=(point-Player).sqrMagnitude;
                if(distance>=best) continue;
                part=index;
                best=distance;
                Set(Job.Remove,"scrap.strip",point);
            }
        }

        public void Act()
        {
            Guide();
            if(!Enabled) return;
            var s=State;
            int income=0;
            switch(job)
            {
                case Job.Enter:TryUnlock(false);return;
                case Job.Fly:TryUnlock(true);return;
                case Job.Remove:
                    s.carriedSection=part+1;
                    s.salvageMask|=1<<part;
                    s.pendingFrame=part%4==3;
                    s.scrapStep=part%4==0?1:2;
                    break;
                case Job.Tires:income=plan.tireReward;s.scrapStep=0;break;
                case Job.Crush:s.scrapStep=3;break;
                case Job.Melt:s.scrapStep=4;break;
                case Job.Sell:
                    income=plan.metalReward;
                    s.scrapStep=0;
                    if(s.pendingFrame) s.vehicles++;
                    s.pendingFrame=false;
                    if(s.salvageMask==4095) s.salvageMask=0;
                    break;
                case Job.Plane:s.carriedSection=part+1;s.planeMask|=1<<part;s.scrapStep=5;break;
                case Job.Hangar:if(!AtAirport)return;s.scrapStep=0;break;
                case Job.Finish:s.airportRestored=true;income=plan.aircraftReward;break;
                default:return;
            }
            Refresh();
            if (s.scrapStep==0) s.carriedSection=0;
            if(income>0)model.ContractIncome(income);
            else model.ParkChanged();
        }
    }
}
