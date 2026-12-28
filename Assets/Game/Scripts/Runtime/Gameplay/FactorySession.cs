using UnityEngine;
using Object = UnityEngine.Object;

namespace TrashEmpire
{
    internal sealed class FactorySession
    {
        readonly CityShift city;
        readonly CityUpkeep upkeep;
        readonly FactoryPlan p;
        readonly MarketSession market;
        readonly Playground yard;
        readonly ParkSession park;
        readonly ShiftModel model;
        readonly IGameAudio audio;
        readonly Transform sorter, mold, worker, cargo, finishedLoad;
        readonly Transform[] sorted, crates;
        readonly CrewMotion motion;
        readonly Vector3 cafe;
        readonly Vector3[] route;
        float cooldown;

        public ProductionPorter Porter { get; }
        public Transform SorterView => sorter;
        public Transform MoldView => mold;
        public Transform WorkerView => worker;
        public FactoryState State => yard.State.factory;
        public bool Open => market.Open && market.Clear;
        public bool Sorting => State.sortingPaid >= p.sortingCost;
        public bool Hired => State.workerPaid >= p.workerCost;
        public bool Molding => State.moldPaid >= p.moldCost;
        public string Goal => !Sorting ? "works.sort" : !Hired ? "works.hire" :
            !Molding ? "works.mold" : State.made < p.crateGoal ? "works.goal" : "works.done";
        public string Item(bool team) => team ? "works.hire" : Sorting ? "works.mold" : "works.sort";
        public int Due(bool team) => Mathf.Max(0, team ? p.workerCost-State.workerPaid :
            Sorting ? p.moldCost-State.moldPaid : p.sortingCost-State.sortingPaid);
        public bool Locked(bool team) => team ? !Sorting : Sorting && !Hired;

        [VContainer.Inject]
        public FactorySession(CityUpkeep upkeep, CityShift city, FactoryPlan plan, ShiftModel model, Playground yard,
            ParkSession park, MarketSession market, IGameAudio audio)
        {
            this.upkeep = upkeep;
            this.city = city;
            this.model = model;
            this.market = market;
            this.park = park;
            this.yard = yard;
            this.audio = audio;
            p = plan;
            var root = new GameObject("Industrial production").transform;
            root.SetParent(city.transform,false);
            Porter=new ProductionPorter(yard,model,root);
            sorter = Object.Instantiate(p.sorter,p.sortingPosition,Quaternion.identity,root);
            mold = Object.Instantiate(p.mold,p.moldingPosition,Quaternion.identity,root);
            worker = Object.Instantiate(p.worker,root);
            motion = worker.GetComponent<CrewMotion>();
            motion.Initialize(model.Config.motion);
            cargo = Object.Instantiate(model.Config.park.glass,motion.Load);
            cargo.localPosition = Vector3.zero;
            finishedLoad=Object.Instantiate(p.sortedGlass,motion.Load);
            finishedLoad.localPosition=Vector3.zero;
            var point = model.Config.park.recycling;
            cafe = new Vector3(point.x,model.Config.groundHeight,point.y) + p.cafeOffset;
            route = new Vector3[p.workerPath.Length + 2];
            route[0] = cafe;
            for (int i=0;i<p.workerPath.Length;i++)
                route[i+1] = new Vector3(p.workerPath[i].x,model.Config.groundHeight,p.workerPath[i].y);
            route[^1] = p.sortingPosition + p.intake;
            Transform[] Stack(Transform parent, Transform prefab)
            {
                var result = new Transform[p.capacity];
                for (int i=0;i<result.Length;i++)
                {
                    result[i] = Object.Instantiate(prefab,parent);
                    result[i].localPosition = p.output + Vector3.up * (p.stackStep*i);
                }
                return result;
            }
            sorted = Stack(sorter,p.sortedGlass);
            crates = Stack(mold,p.crate);
            Refresh();
        }

        public void Refresh()
        {
            Porter.Refresh();
            sorter.gameObject.SetActive(Open && Sorting);
            mold.gameObject.SetActive(Open && Molding);
            worker.gameObject.SetActive(Open && Hired);
            worker.position = State.workerPosition == Vector3.zero ? cafe : State.workerPosition;
            cargo.gameObject.SetActive(State.transit > 0 && State.sortedTransit==0);
            finishedLoad.gameObject.SetActive(State.sortedTransit>0);
            // Keep the physical stack capped. The station readout shows the exact reserve.
            for (int i=0;i<p.capacity;i++)
            {
                sorted[i].gameObject.SetActive(i<State.sorted);
                crates[i].gameObject.SetActive(i<State.crates);
            }
        }

        public void Buy(bool team)
        {
            if (!Open || Locked(team) || Due(team)==0 || model.Cash==0) return;
            int amount = model.Pay(Due(team),team?"sorter_worker":Sorting?"molder":"sorter");
            bool completing = amount == Due(team);
            if (team) State.workerPaid += amount;
            else if (!Sorting) State.sortingPaid += amount;
            else State.moldPaid += amount;
            if (completing) audio.Play(Sound.Upgrade);
            model.ParkChanged();
        }

        bool DispatchReady => city.marketSale && model.MarketOpen &&
            State.sorted>=Mathf.Clamp(p.dispatchAt,1,p.SortedCapacity);

        bool Walk(Vector3 goal,float dt)
        {
            var delta=goal-worker.position;
            if(delta.sqrMagnitude<.00001f) return true;
            delta.y=0;
            if(delta.sqrMagnitude>.00001f) worker.forward=delta;
            worker.position=State.workerPosition=Vector3.MoveTowards(worker.position,goal,p.speed*model.Rate(Investment.Collectors)*dt);
            return false;
        }

        // Use the existing industrial path back to the cafe, then cross both market gates.
        void SellGlass(float dt)
        {
            var s=State;
            var config=model.Config;
            var goal=s.saleLeg switch {
                1 or 5 => new Vector3(0,config.groundHeight,config.passageStart),
                2 or 4 => new Vector3(0,config.groundHeight,config.passageEnd),
                3 => city.marketSale.position,
                _ => cafe
            };
            goal.y=config.groundHeight;
            if(!Walk(goal,dt)) return;
            if(s.saleLeg==3){
                int price=model.Price(Cargo.SortedGlass,Kiosk.Market);
                if(price<=0) return;
                int count=s.sortedTransit;
                s.sortedTransit=0;
                s.saleLeg=4;
                motion.Pickup();
                model.SellAssistantBatch(count,count*price);
                return;
            }
            s.saleLeg=s.saleLeg>=6 ? 0 : s.saleLeg+1;
        }

        void Carry(float dt)
        {
            var s = State;
            s.waypoint = Mathf.Clamp(s.waypoint,0,route.Length-1);
            if(s.saleLeg>0){ SellGlass(dt); return; }
            bool collect=s.sortedTransit==0 && DispatchReady && (s.transit==0 || s.glass>=p.capacity);
            bool atSorter=s.waypoint==route.Length-1;
            if(!Walk(collect && atSorter ? p.sortingPosition+p.output : route[s.waypoint],dt)) return;
            if(s.sortedTransit>0){
                if(s.waypoint>0) s.waypoint--;
                else s.saleLeg=1;
                return;
            }
            if(collect){
                if(!atSorter){ s.waypoint++; return; }
                s.sortedTransit=Mathf.Min(s.sorted,p.dispatchBatch,p.carryLimit);
                s.sorted-=s.sortedTransit;
                motion.Pickup();
                model.ParkChanged();
                return;
            }
            if (s.transit == 0 && s.waypoint>0) { s.waypoint--; return; }
            if (s.transit > 0 && !atSorter) { s.waypoint++; return; }
            if (s.transit == 0)
            {
                int free = Mathf.Clamp(p.capacity-s.glass,0,p.carryLimit);
                while (s.transit < free)
                {
                    var item = upkeep.NearestGround(1,worker.position,model.Radius,Cargo.Glass);
                    if (!item || !upkeep.TakeGround(1,item)) break;
                    s.transit++;
                }
                s.transit += park.TakeGlass(free-s.transit);
                if (s.transit == 0) return;
            }
            else
            {
                int count = Mathf.Min(s.transit,p.capacity-s.glass);
                if (count <= 0) return;
                s.glass += count;
                s.transit -= count;
            }
            motion.Pickup();
            model.ParkChanged();
        }

        bool Near(Vector3 target) => Vector3.Distance(city.worker.position,target) < p.radius;

        Vector3 YardEntrance()
        {
            var plan = model.Config.playground;
            return city.worker.position.x > -model.Config.halfWidth ?
                new Vector3(-model.Config.halfWidth,0,plan.origin.z) : plan.origin+plan.output;
        }

        public void Guide(ref Vector3 target, ref string hint, Transform bottle)
        {
            var s = State;
            if (market.Inside && model.Count>0) return;
            if (market.Inside && Molding && s.delivery.phase == Trip.Available)
            {
                hint = "trip.accept";
                target = city.worker.position;
                return;
            }
            if (city.worker.position.z > model.Config.passageStart)
            {
                hint = "task.return";
                target = Vector3.forward * model.Config.passageStart;
            }
            else if (model.Glass && Sorting && s.glass < p.capacity)
            {
                hint = "works.feed";
                target = p.sortingPosition+p.intake;
            }
            else if (model.Load == Cargo.Block && Molding)
            {
                hint = "works.insert";
                target = p.moldingPosition+p.intake;
            }
            else if (Hired && !Molding && model.Count==0 && s.sorted>=Mathf.Min(p.SortedCapacity,model.Capacity) &&
                model.Operational(4) && yard.State.bales==0 && yard.State.blocks==0)
            {
                hint = "works.pick";
                target = p.sortingPosition+p.output;
            }
            else if (yard.Inside) return;
            else if (model.Count>0 && model.Load != Cargo.Bottle)
            {
                hint = "yard.sell";
                target = city.sale;
            }
            else if (model.Count>0 && !model.Full && bottle && Vector3.Distance(city.worker.position,city.crusher)>model.Config.crusherRadius)
            {
                hint = "learn.bottles";
                target = bottle.position;
            }
            else if (model.Count>0)
            {
                hint = "yard.plastic";
                target = city.crusher;
            }
            else if (s.crates>0)
            {
                hint = "works.take";
                target = p.moldingPosition+p.output;
            }
            else if (s.sorted>0 && (!Molding || s.sorted>=p.SortedCapacity))
            {
                hint = "works.pick";
                target = p.sortingPosition+p.output;
            }
            else if (Molding && s.blocks>=p.blocksPerCrate)
            {
                hint = "works.wait";
                target = p.moldingPosition+p.output;
            }
            else if (Molding && yard.State.blocks > 0)
            {
                hint = "yard.take";
                target = YardEntrance();
            }
            else if (Molding && yard.State.mode == PlasticMode.Sell && s.delivery.phase == Trip.Loading && yard.State.MissingPlastic(model.Config.playground,model)>0)
            {
                hint = "route.switch";
                target = city.crusher;
            }
            else if (Molding && yard.State.mode == PlasticMode.Auto && s.delivery.phase == Trip.Available)
            {
                hint = "trip.accept";
                target = city.worker.position;
            }
            else if (Molding && yard.Reserve && bottle)
            {
                hint = "learn.bottles";
                target = bottle.position;
            }
            else if (Molding)
            {
                hint = "yard.go";
                target = YardEntrance();
            }
            else
            {
                hint = Hired ? "works.pick" : "park.glass";
                target = Hired ? p.sortingPosition+p.output : cafe;
            }
        }

        public bool Tick(float dt)
        {
            Porter.Tick(dt);
            if (!Open || !Sorting) return false;
            if (Hired && (model.Operational(4) || State.sortedTransit>0 || State.saleLeg>0)) Carry(dt);
            var s = State;
            int sortedBefore=s.sorted, madeBefore=s.made;
            if (model.Operational(4) && s.Advance(p,dt,model.Rate(Investment.Sorter),model.Rate(Investment.Molder)))
            {
                yard.State.requests.Record(RequestKind.Glass,s.sorted-sortedBefore);
                yard.State.requests.Record(RequestKind.Crates,s.made-madeBefore);
                if (Near(p.sortingPosition+p.output) || Near(p.moldingPosition+p.output)) audio.Play(Sound.PressReady);
                model.ParkChanged();
            }
            cooldown -= dt;
            if (cooldown > 0) return false;
            Cargo input;
            if (model.Operational(4) && Near(p.sortingPosition+p.intake) && model.Carries(Cargo.Glass) && s.glass < p.capacity)
            {
                input = Cargo.Glass;
                s.glass++;
            }
            else if (model.Operational(4) && Molding && Near(p.moldingPosition+p.intake) && model.Carries(Cargo.Block) &&
                s.blocks+s.Carried(Cargo.Block) < Mathf.Max(p.capacity,p.blocksPerCrate))
            {
                input = Cargo.Block;
                s.blocks++;
            }
            else
            {
                if (Near(p.sortingPosition+p.output) && s.sorted>0 && model.CanTakeProduct(Stop.Sorter,Cargo.SortedGlass))
                {
                    s.sorted--;
                    model.Add(Cargo.SortedGlass);
                }
                else if (Molding && Near(p.moldingPosition+p.output) && s.crates>0 && model.CanTakeProduct(Stop.Molder,Cargo.Crate))
                {
                    s.crates--;
                    model.Add(Cargo.Crate);
                }
                else return false;
                cooldown = model.Config.pickupInterval;
                return true;
            }
            model.Remove(input);
            audio.Play(Sound.PressFeed);
            cooldown = model.Config.saleInterval;
            return false;
        }
    }
}
