using UnityEngine;
using Object = UnityEngine.Object;

namespace TrashEmpire
{
    internal sealed class Playground
    {
        readonly PlaygroundPlan p;
        readonly ParkSession park;
        readonly ShiftModel model;
        readonly Transform actor, root, ride, press, truck, gate, bin, stock, load;
        readonly HydraulicPress hydraulic;
        internal DistrictGates Gates { get; }
        public string GateHint(out Vector3 point) => Gates.Hint(actor.position,Active,Finished,out point);
        readonly Transform[] blocks, bales;
        readonly Transform[] boxes, seats;
        float next;
        public Transform RideView => ride;
        public Transform Seat(int i) => seats[i];
        float rideBoost;

        // Use the same transforms in play mode and in the editor's sun bake.
        internal static void PlaceScenery(PlaygroundPlan p, System.Func<Transform, Vector3, Transform> Place)
        {
            Place(p.ground, Vector3.zero);
            Place(p.slide, new Vector3(-8,0,5));
            Place(p.swing, new Vector3(-8,0,-5));
            Place(p.kiosk, p.sale + Vector3.forward * 1.7f);
        }

        public void Spin(float dt)
        {
            if (!Finished || model.Residents.districts[2].AmenityDown) return;
            var plan = model.Config.projects;
            rideBoost = Mathf.MoveTowards(rideBoost,State.projects.Built(plan,2) ? 1 : 0,dt/plan.accelerationSeconds);
            ride.Rotate(Vector3.up,p.turnSpeed*dt*Mathf.Lerp(1,plan.rideMultiplier,rideBoost));
        }
        public Transform TruckView => truck;
        public Transform PressView => press;
        public Workshop State { get; private set; }
        public bool Active => park.Running;
        public bool InIndustry => Finished && model.Config.industry.Inside(actor.position,p);
        public bool Inside => Active && !InIndustry && actor.position.x < p.origin.x + p.halfSize.x;
        public bool CanRoute => Active && Built && Hired;
        public int SeatsLeft => Mathf.Max(0,p.seats-State.installed);
        public int BoxesLeft => Total-State.Clean;
        public bool CleanupNeeded => Active && SeatsLeft==0 && BoxesLeft>0;
        public bool Repairing => CanRoute && SeatsLeft>0;
        public bool Reserve => CanRoute && State.NeedsPlastic(p,model);

        public void Route(PlasticMode mode)
        {
            if (!CanRoute || State.mode == mode) return;
            State.mode = mode;
            model.ParkChanged();
        }
        public bool Built => State.paid >= p.pressCost;
        public bool Hired => State.hired >= p.loaderCost;
        public bool Finished => State.installed >= p.seats && State.Clean == boxes.Length;
        public int Total => boxes.Length;
        public bool EntryClear => State.Clean >= p.pileSize;

        [VContainer.Inject]
        public Playground(PlaygroundPlan plan, ParkSession park, ShiftModel model, CityShift city)
        {
            p = plan;
            this.park = park;
            this.model = model;
            actor = city.worker;
            root = new GameObject("Playground").transform;
            root.SetParent(city.transform, false);
            root.position = p.origin;
            Transform Place(Transform source, Vector3 at)
            {
                var t = Object.Instantiate(source, root);
                t.localPosition = at;
                return t;
            }
            PlaceScenery(p, Place);
            Gates = new DistrictGates(root,model.Config);
            gate = Place(p.gate, Vector3.left * p.halfSize.x);
            ride = Place(p.ride, p.carousel);
            press = Place(p.pressView, p.press);
            hydraulic = press.GetComponent<HydraulicPress>();
            bin = Place(p.bin, p.supply);
            stock = Place(p.cardboard, p.supply + Vector3.up);
            truck = Place(p.loader, Vector3.zero);
            ContactShadows.Vehicle(truck);
            load = Object.Instantiate(model.Line.Recipe.product, truck);
            load.localPosition = new Vector3(0,1,.67f);
            Transform[] CreateStacks(Transform prefab, int columns, float z)
            {
                var items = new Transform[columns * p.stackHeight];
                for (int i = 0; i < items.Length; i++)
                {
                    float x = (i / p.stackHeight - (columns - 1) * .5f) * p.bundleSpacing.x;
                    float y = p.floor + i % p.stackHeight * p.bundleSpacing.y;
                    items[i] = Place(prefab, p.output + new Vector3(x, y, z));
                }
                return items;
            }
            blocks = CreateStacks(p.block, Mathf.CeilToInt((float)p.seats / p.stackHeight), p.bundleSpacing.z * .5f);
            bales = CreateStacks(p.bale, p.baleColumns, -p.bundleSpacing.z * .5f);
            seats = new Transform[p.seats];
            for (int i=0; i<seats.Length; i++)
            {
                var t = seats[i] = Object.Instantiate(p.seat, ride);
                t.localRotation = Quaternion.Euler(0,i*360f/p.seats,0);
                t.localPosition = t.localRotation * Vector3.forward * p.seatRadius;
            }
            boxes = new Transform[p.litter.Length];
            for (int i=0; i<boxes.Length; i++)
            {
                var point = p.litter[i];
                boxes[i] = Place(p.cardboard, new Vector3(point.x,p.floor,point.y));
                boxes[i].localScale *= .76f + .04f * (i%3);
                boxes[i].localRotation = Quaternion.Euler(0, (i*17)%31-15, 0);
            }
            Restore(null);
        }

        public void Restore(Workshop saved)
        {
            State = saved ?? new Workshop { truck = p.truckRoute[0], refill = p.refill };
            model.Development=State.development??=new Development();
            System.Array.Resize(ref State.development.levels,Development.Count);
            model.Boosts=State.boosts??=new BoostState();
            model.Journal=State.journal??=new EconomyJournal();
            State.rewards??=new CityRewards();
            State.requests??=new DistrictRequests();
            System.Array.Resize(ref State.requests.slots,DistrictRequests.Areas);
            State.projects ??= new ProjectProgress();
            model.Projects = State.projects;
            State.factory ??= new FactoryState();
            State.factory.delivery ??= new DeliveryState();
            System.Array.Resize(ref State.cleared, boxes.Length);
            Gates.Restore(Active,Finished);
            Refresh();
        }

        public void Refresh()
        {
            model.PlaygroundOpen = Active;
            model.RepairBlocksNeeded = Active ? SeatsLeft : 0;
            model.MarketOpen = Active && Finished;
            // Keep the district visible while PlayerDriver still limits travel to the residential edge.
            press.gameObject.SetActive(Active && Built);
            truck.gameObject.SetActive(Active && Hired);
            truck.position = State.truck;
            load.gameObject.SetActive(State.shipment > 0);
            for (int i = 0; i < blocks.Length; i++) blocks[i].gameObject.SetActive(i < State.blocks);
            for (int i = 0; i < bales.Length; i++) bales[i].gameObject.SetActive(i < State.bales);
            gate.gameObject.SetActive(!Finished);
            bin.gameObject.SetActive(EntryClear);
            stock.gameObject.SetActive(EntryClear && State.stock > 0);
            for(int i=0;i<boxes.Length;i++) boxes[i].gameObject.SetActive(Active && !State.cleared[i]);
            for(int i=0;i<seats.Length;i++) seats[i].gameObject.SetActive(i<State.installed);
        }

        public int Due(bool team) => team ? p.loaderCost-State.hired : p.pressCost-State.paid;
        public bool CanBuy(bool team) => Active && EntryClear && (!team || Built) && Due(team)>0 && model.Cash>0;
        public void Buy(bool team)
        {
            if (!CanBuy(team)) return;
            int amount = model.Pay(Due(team),team?"loader":"press");
            if (team) State.hired += amount; else State.paid += amount;
            model.ParkChanged();
        }

        void Transport(float dt)
        {
            var s = State;
            if (!s.returning && s.waypoint == 0)
            {
                if (!Reserve && s.shipment == 0) return;
                if (s.shipment < p.truckCapacity && Reserve && model.Line.Take())
                {
                    s.shipment++;
                    model.ParkChanged();
                }
                if (s.shipment == 0 || s.shipment < p.truckCapacity && (model.Operational(0) && model.Line.Running || model.Line.Output>0) && Reserve) return;
                s.waypoint++;
            }
            var target = p.truckRoute[s.waypoint];
            s.truck = Vector3.MoveTowards(s.truck,target,p.truckSpeed*model.Rate(Investment.Loaders)*dt);
            truck.position = s.truck;
            if (s.truck != target) { truck.LookAt(target); return; }
            if (s.waypoint == p.truckRoute.Length-1)
            {
                s.flakes += s.shipment;
                s.shipment = 0;
                s.returning = true;
                model.ParkChanged();
            }
            if (s.waypoint == 0) s.returning = false;
            else s.waypoint += s.returning ? -1 : 1;
        }

        bool Near(Vector3 local) => Vector3.Distance(actor.position,root.position+local)<p.radius;
        public int Nearest()
        {
            int best=-1;
            float distance=float.MaxValue;
            for(int i=0;i<boxes.Length;i++)
            {
                if(State.cleared[i]) continue;
                float d=(actor.position-boxes[i].position).sqrMagnitude;
                if(d<distance){best=i;distance=d;}
            }
            return best;
        }

        internal void Refill(float dt)
        {
            if (!Active || !EntryClear || State.stock >= p.pileSize || (State.refill -= dt) > 0) return;
            State.stock = p.pileSize;
            State.refill = p.refill;
            model.ParkChanged();
        }

        public void Tick(float dt)
        {
            if (!Active) return;
            Gates.Tick(dt,Finished);
            var s=State;
            Spin(dt);
            if (Hired && model.Operational(2)) Transport(dt);
            if (Built && model.Operational(2) && s.Tick(p,dt*model.Rate(Investment.Press))) model.ParkChanged();
            if (Built && hydraulic) hydraulic.Draw(s,p);
            Refill(dt);
            next -= dt;
            if(!Inside || next>0) return;
            if(Near(p.sale) && model.Count>0) model.Sell(false,Kiosk.Playground);
            else if(Built && model.Operational(2) && Near(p.intake) && model.Carries(Cargo.Cardboard))
            {
                s.boxes++;
                model.Remove(Cargo.Cardboard);
            }
            else if(Near(p.repair) && model.Carries(Cargo.Block) && SeatsLeft>0)
            {
                s.installed++;
                model.Remove(Cargo.Block);
            }
            else if(Near(p.output) && s.blocks>0 && model.CanTakeProduct(Stop.Press,Cargo.Block))
            {
                s.blocks--;
                model.Add(Cargo.Block);
            }
            else if(Near(p.output) && s.bales>0 && model.CanTakeProduct(Stop.Press,Cargo.Bale))
            {
                s.bales--;
                model.Add(Cargo.Bale);
            }
            else if(model.CanPickUp(Cargo.Cardboard) && !Near(p.sale) && !Near(p.intake) && !Near(p.output))
            {
                int i=Nearest();
                if(i>=0 && Vector3.Distance(boxes[i].position,actor.position)<model.Radius)
                    s.cleared[i]=true;
                else if(EntryClear && Near(p.supply) && s.stock>0) s.stock--;
                else return;
                model.Add(Cargo.Cardboard);
            }
            else return;
            next=model.Count>0 && model.Load==Cargo.Cardboard ? model.PickupInterval : model.Config.pickupInterval;
        }

        public string Goal => Finished ? "yard.done" : SeatsLeft==0 ? "yard.clean" : !EntryClear ? "yard.entry" : !Built ? "yard.press" :
            !Hired ? "yard.loader" : "yard.repair";

        public void GuideCleanup(ref Vector3 target,ref string hint)
        {
            if(!Active || SeatsLeft!=0 || model.ReservedOutput.HasValue || !model.CanCarry(Cargo.Cardboard)) return;
            int i=Nearest();
            if(i<0) return;
            target=boxes[i].position;
            hint="yard.collect";
        }

        public void GuideRepair(Vector3 crusher, Transform bottle, ref Vector3 target, ref string hint)
        {
            if (!Repairing) return;
            if (model.Carries(Cargo.Block))
            {
                target = root.position+p.repair;
                hint = "yard.fit";
                return;
            }
            if (State.blocks>0 && model.CanCarry(Cargo.Block))
            {
                target = root.position+p.output;
                hint = "yard.takeBlock";
                return;
            }
            if (!model.CanCarry(Cargo.Block) && !model.Carries(Cargo.Bottle)) return;
            if (State.job==Cargo.Block || State.flakes>=p.inputPerUnit || State.shipment>=p.inputPerUnit-State.flakes)
            {
                target = root.position+p.output;
                hint = State.job!=Cargo.Block && State.flakes<p.inputPerUnit ? "yard.transit" : "yard.waitBlock";
                return;
            }
            target = crusher;
            if (State.mode==PlasticMode.Sell) hint = "route.switch";
            else if (model.Carries(Cargo.Bottle)) hint = "yard.plastic";
            else if (bottle && model.CanCarry(Cargo.Bottle))
            {
                target = bottle.position;
                hint = "learn.bottles";
            }
            else hint = "yard.plastic";
        }

        public Vector3 Guide(out string key)
        {
            key="yard.go";
            if(!Inside)
            {
                if (actor.position.x < -model.Config.halfWidth) return root.position+Vector3.right*(p.halfSize.x-1);
                return new Vector3(-model.Config.halfWidth,0,p.origin.z);
            }
            if(model.Count>0 && Near(p.sale)){key="yard.sell";return root.position+p.sale;}
            if(model.Carries(Cargo.Block) && SeatsLeft>0){key="yard.fit";return root.position+p.repair;}
            if(model.Load==Cargo.Cardboard && Built && (model.Full || Near(p.intake) || Nearest()<0)){key="yard.feed";return root.position+p.intake;}
            if(model.Count>0 && (model.Load!=Cargo.Cardboard || model.Full || Nearest()<0)){key="yard.sell";return root.position+p.sale;}
            if(model.Count==0 && State.blocks+State.bales>0){key="yard.take";return root.position+p.output;}
            int i=Nearest();
            if(i>=0){key="yard.collect";return boxes[i].position;}
            if(Reserve){key="yard.plastic";return root.position+Vector3.right*p.halfSize.x;}
            key="yard.bin";
            return root.position+p.supply;
        }
    }
}
