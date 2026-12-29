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
        public bool Enabled => !Busy && job!=Job.Wait && InReach && (Price==0 || CanUnlock(job==Job.Fly));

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
            model.Pay(airport ? plan.flightsCost : plan.admission,airport?"airport":"scrapyard");
            if (airport) State.airportOpen=true;
            else State.salvageOpen=true;
            Refresh();
            model.ParkChanged();
            return true;
        }
        static readonly string[] SectionNames={"air.left","air.right","air.tail","air.nose","air.aft","air.forward"};
        int part;
        enum Job { Wait, Enter, Fly, Remove, Tires, Crush, Melt, Sell, Plane, Hangar, Finish, AcceptContract }
        Job job;
        float duration;
        public bool Busy => duration>0;
        public bool Stripping => Busy && job is Job.Remove or Job.Plane;
        public bool Aircraft => Busy && job==Job.Plane;
        public bool Unloading => Busy && job==Job.Hangar;
        public bool DeparturePending { get; private set; }
        public void AcknowledgeDeparture()=>DeparturePending=false;
        public ScrapHauler Hauler { get; }
        public AirFreight Freight { get; }
        public bool Crushing => Busy && job==Job.Crush;
        public int Section => part;
        public float Elapsed { get; private set; }
        public float Progress => Busy ? Mathf.Clamp01(Elapsed/duration) : 0;

        // An empty bay is the persistent delivery request. Never respawn an unsold frame.
        internal static int NextBay(Workshop state)
        {
            for(int i=0;i<3;i++) if(NeedsCar(state,i)) return i;
            return -1;
        }

        static bool NeedsCar(Workshop state,int bay)
        {
            if(bay<0 || bay>=3) return false;
            int mask=15<<(bay*4);
            if((state.salvageMask&mask)!=mask) return false;
            if(state.metalQueue?.Contains(bay+1)==true) return false;
            return !state.pendingFrame || state.carriedSection>0 && (state.carriedSection-1)/4!=bay;
        }

        public bool Collected(int bay)=>(State.collectionMask&(1<<bay))!=0;
        public bool Rare(int bay)=>!Collected(bay) && (State.rareMask&(1<<bay))!=0;
        public bool CanRestore=>!Busy && InReach && job==Job.Remove && part%4==0 && Rare(part/4);

        public bool RestoreCar(int bay)
        {
            Guide();
            if(!CanRestore || part/4!=bay || model.Cash<plan.restorationCost) return false;
            model.Pay(plan.restorationCost);
            State.collectionMask|=1<<bay;
            State.rareMask&=~(1<<bay);
            State.salvageMask|=15<<(4*bay);
            Refresh();
            model.ParkChanged();
            return true;
        }

        public int RequestedBay => State.salvageOpen ? NextBay(State) : -1;
        public bool Deliver(int bay)
        {
            if(!State.salvageOpen || !NeedsCar(State,bay)) return false;
            var delta=Player-plan.Yard((bay-1)*plan.spacing,0);
            if(delta.x*delta.x+delta.z*delta.z<plan.bayClearance*plan.bayClearance) return false;
            if(State.bayDeliveries==null || State.bayDeliveries.Length!=3) State.bayDeliveries=new int[3];
            if(!Collected(bay) && State.bayDeliveries[bay]++%Mathf.Max(1,plan.rareInterval)==0)
                State.rareMask|=1<<bay;
            State.salvageMask&=~(15<<(bay*4));
            Refresh();
            model.ParkChanged();
            return true;
        }

        public void Tick(float dt)
        {
            Hauler.Tick(dt*model.Rate(Investment.Freight));
            if(State.airportOpen && Freight.Tick(dt*model.Rate(Investment.Freight))) model.ParkChanged();
            if(!Busy) return;
            Elapsed+=dt;
            if(Elapsed<duration) return;
            duration=0;
            Complete();
        }

        public SalvageSession(ShiftModel model,Playground yard,CityShift city)
        {
            this.model=model;
            this.yard=yard;
            this.city=city;
            plan=model.Config.salvage;
            Hauler=new ScrapHauler(yard,model);
            Freight=new AirFreight(yard,plan);
        }

        public void Refresh()
        {
            if (!city.salvageGate) return;
            var s=State;
            city.salvageGate.SetActive(!s.salvageOpen);
            city.airGate.SetActive(!s.airportOpen);
            for(int i=0;i<city.wreckParts.Length;i++) city.wreckParts[i].SetActive((s.salvageMask & (1<<i))==0 && !(Stripping && !Aircraft && part==i));
            for(int i=0;i<city.airParts.Length;i++) city.airParts[i].SetActive((s.planeMask & (1<<i))==0 && !(Aircraft && part==i));
        }

        void Set(Job action,string key,Vector3 target)
        {
            job=action;
            Hint=key;
            Target=target;
        }

        public void Guide()
        {
            if(Busy) return;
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
                if(s.airportRestored && !s.aircraftContract)
                    Set(Job.AcceptContract,"air.offer",plan.Air(plan.hangarDoor.x,plan.hangarDoor.y));
                else if(s.scrapStep==5) Set(Job.Hangar,"scrap.hangar",plan.Air(plan.hangarDoor.x,plan.hangarDoor.y));
                else if(Done==Required && (Freight.Pending || s.aircraftContract)) Set(Job.Wait,"air.wait",plan.Air(12,8));
                else if(Done==Required) Set(Job.Finish,"scrap.finish",plan.Air(12,8));
                else
                {
                    part=Done switch {0=>2,1=>Player.x<plan.airportCenter.x-1?0:1,2=>(s.planeMask&1)==0?0:1,3=>3,4=>4,_=>5};
                    Set(Job.Plane,SectionNames[part],plan.SectionPoint(part));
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
                Set(Job.Remove,index%4==0 && Rare(i) ? "cars.rare" : "scrap.strip",point);
            }
            if(Hint==null) Set(Job.Wait,"scrap.tow",plan.Yard(0,plan.towLane));
        }

        public int FlightReward=>!State.aircraftContract ? plan.aircraftContractReward :
            State.agreedFlightReward>0 ? State.agreedFlightReward : plan.legacyContractReward;
        public bool FlightReady => State.aircraftContract && !Busy && State.scrapStep!=5 &&
            !Freight.Pending && city.airParts.Length>0 && State.planeMask==(1<<city.airParts.Length)-1;
        public int FrameReward => State.unclaimedFrame;
        public bool RewardPending => FrameReward>0 || FlightReady;

        public bool ClaimFlight()
        {
            if(!FlightReady) return false;
            int amount=FlightReward;
            State.agreedFlightReward=0;
            State.aircraftContract=false;
            State.rewards.flights++;
            State.requests.Record(RequestKind.Flight);
            model.ContractIncome(amount,"PayContract");
            return true;
        }

        public bool ClaimFrame()
        {
            int amount=FrameReward;
            if(amount<=0) return false;
            State.unclaimedFrame=0;
            model.ContractIncome(amount,"Sell");
            return true;
        }

        public void Act()
        {
            Guide();
            if(!Enabled || RewardPending) return;
            duration=job switch {
                Job.Remove=>plan.stripSeconds, Job.Crush=>plan.pressSeconds,
                Job.Melt=>plan.meltSeconds, Job.Plane=>plan.dismantleSeconds, Job.Hangar=>plan.handoverSeconds, _=>0
            };
            if(!Busy){ Complete(); return; }
            Elapsed=0;
            Hint=job switch {
                Job.Remove=>"scrap.stripping",Job.Crush=>"scrap.pressing",Job.Plane=>"air.removing",
                Job.Hangar=>"air.unloading",_=>"scrap.melting"
            };
            var direction=(Aircraft?plan.Air(-1,0):job==Job.Remove?city.wreckParts[part].transform.position:Target+Vector3.forward*3)-Player;
            direction.y=0;
            if(direction.sqrMagnitude>.001f) city.worker.forward=direction;
        }

        void Complete()
        {
            var s=State;
            int income=0;
            switch(job)
            {
                case Job.Enter:TryUnlock(false);return;
                case Job.Fly:TryUnlock(true);return;
                case Job.Remove:
                    s.rareMask&=~(1<<(part/4));
                    s.carriedSection=part+1;
                    s.salvageMask|=1<<part;
                    s.pendingFrame=part%4==3;
                    s.scrapStep=part%4==0?1:2;
                    break;
                case Job.Tires:income=plan.tireReward;s.scrapStep=0;break;
                case Job.Crush:
                    if(s.haulerHired) Hauler.Enqueue();
                    else s.scrapStep=3;
                    break;
                case Job.Melt:s.scrapStep=4;break;
                case Job.Sell:
                    if(s.pendingFrame){
                        s.unclaimedFrame=plan.frameReward;
                        s.FinishCar();
                    }else income=plan.metalReward;
                    s.scrapStep=0;
                    s.pendingFrame=false;
                    break;
                case Job.Plane:
                    s.carriedSection=part+1;
                    s.planeMask|=1<<part;
                    s.scrapStep=5;
                    Freight.Enqueue(part);
                    break;
                case Job.Hangar:if(!AtAirport)return;s.scrapStep=0;break;
                case Job.AcceptContract:
                    if(s.scrapStep!=0 || Freight.Pending || DeparturePending) return;
                    s.agreedFlightReward=plan.aircraftContractReward;
                    s.aircraftContract=true;
                    s.planeMask=0;
                    break;
                case Job.Finish:
                    if(s.airportRestored || Freight.Pending) return;
                    s.airportRestored=true;
                    DeparturePending=true;
                    income=plan.aircraftReward;
                    break;
                default:return;
            }
            Refresh();
            if (s.scrapStep==0) s.carriedSection=0;
            if(income>0)model.ContractIncome(income,job.ToString());
            else model.ParkChanged();
        }
    }
}
