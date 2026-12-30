using UnityEngine;

namespace TrashEmpire
{
    internal sealed class CityUpkeep
    {
        readonly CityShift city;
        readonly ShiftModel model;
        readonly ParkSession park;
        readonly Playground yard;
        readonly MarketSession market;
        readonly Transform[,] litter;
        readonly int[] shown = new int[ResidentState.Areas];
        readonly Vector3[] sites;
        public ResidentPlan Plan => city.config.residents;
        public ResidentState State => model.Residents;
        public int Open => !park.Open || model.Cleaned < model.Total ||
            (!model.Finished && model.Elapsed < Plan.tutorialSeconds) ? 0 :
            !park.Running ? 1 : !yard.Finished ? 2 : !market.Clear ? 3 : IndustryOpen ? 5 : 4;
        bool IndustryOpen => yard.State.factory.sortingPaid >= city.config.factory.sortingCost;
        // Story pickups keep priority. Refuse occupied street positions during the initial cleanup.
        int Spawning => market.Open && market.Clear ? (IndustryOpen ? 5 : 4) : yard.Active && yard.State.Clean == yard.Total ? 3 :
            park.Running ? 2 : 1;

        void RefillUnmonitored(float seconds, BottleField field)
        {
            for (int area = Open; area < Spawning; area++)
            {
                int allowed = -1;
                if (area == 0 && model.Cleaned < model.Total)
                {
                    allowed = 0;
                    for (int j = 0; j < Plan.litterSlots; j++)
                        if (field.Vacant(j * city.plastic.Length / Plan.litterSlots)) allowed |= 1 << j;
                }
                var district = State.districts[area];
                district.Accumulate(Plan,seconds,allowed);
                district.overflow = 0;
            }
        }

        public int Target { get; private set; } = -1;
        public float Work { get; private set; }
        public float Duration(int area)=>area>=0 && State.districts[area].ruined ? Plan.rebuildSeconds : Plan.repairSeconds;
        public float RepairProgress => Mathf.Clamp01(Work/Duration(Target));
        public int CollapseIn(int area)=>Mathf.Max(0,Mathf.CeilToInt(Plan.collapseSeconds-State.districts[area].brokenSeconds));
        public int AwaySeconds { get; private set; }
        public int Earnings { get; private set; }
        public int Collected { get; private set; }
        public bool Report { get; set; }

        [VContainer.Inject]
        public CityUpkeep(CityShift city, ShiftModel model, ParkSession park, Playground yard, MarketSession market, ITimeProvider clock)
        {
            this.clock = clock;
            this.city = city;
            this.model = model;
            this.park = park;
            this.yard = yard;
            this.market = market;
            var c = city.config;
            sites = new[] { city.crusher, Ground(c.park.valve), c.playground.origin + c.playground.intake,
                c.delivery.Point(c.delivery.route.Length-1), c.factory.sortingPosition+c.factory.intake };
            // Cache street positions before the main bottle pool reuses collected transforms.
            var root = new GameObject("District litter").transform;
            root.SetParent(city.transform, false);
            litter = new Transform[ResidentState.Areas, Plan.litterSlots];
            for (int i = 0; i < ResidentState.Areas; i++)
            for (int j = 0; j < Plan.litterSlots; j++)
            {
                Vector3 pos = i switch
                {
                    0 => city.plastic[j * city.plastic.Length / Plan.litterSlots].position,
                    1 => Ground((j % 2 == 0 ? c.park.terrace : c.park.paths)[j / 2]),
                    2 => c.playground.origin + Ground(c.playground.litter[j * c.playground.litter.Length / Plan.litterSlots]),
                    4 => Ground(c.industry.litter[j * c.industry.litter.Length / Plan.litterSlots]),
                    _ => market.Point(j * market.Total / Plan.litterSlots)
                };
                var prefab = Plan.Kind(j) switch
                {
                    Cargo.Cardboard => c.playground.cardboard,
                    Cargo.Glass => c.park.glass,
                    _ => city.bottlePrefab
                };
                var item = litter[i,j] = Object.Instantiate(prefab, root);
                MobileShadows.SkipSmallItem(item);
                item.localRotation = Quaternion.Euler(0,j*137.5f,0);
                pos.y = c.park.litterHeight;
                item.position = pos;
                item.gameObject.SetActive(false);
            }
        }

        static Vector3 Ground(Vector2 p) => new(p.x, 0, p.y);
        public bool Festival => yard.State.projects.Remaining(yard.State.factory.delivery.completed)>0;
        int Amenities => (park.Running ? 1<<1 : 0) | (yard.Finished ? 1<<2 : 0) | (Festival ? 1<<3 : 0);
        public int Trend(int area)
        {
            if(area<0 || area>=Open) return 0;
            var d=State.districts[area];
            float rate=Plan.AngerRate(d.Count);
            if(rate<0 && d.anger>0) return -1;
            if(rate>0 && d.anger<Plan.critical && (!Bonus(area) || Plan.amenityReduction<100)) return 1;
            return 0;
        }

        public bool Bonus(int area) => State.HasBonus(area,Amenities);
        public bool TargetsAmenity(int area) => State.TargetsAmenity(area,Amenities);
        public Vector3 AmenitySite(int area) => area==2
            ? city.config.playground.origin+city.config.playground.repair
            : city.config.projects.gardenPosition-city.config.projects.garlandOffset;
        public Vector3 FacilitySite(int area) => sites[area];
        public Vector3 Site(int area) => State.districts[area].AmenityDown ? AmenitySite(area) : sites[area];
        // Predict with the same target selector used by ResidentState.Advance.
        public int RiskTarget(int area)
        {
            var d=State.districts[area];
            return (d.broken ? d.AmenityDown : TargetsAmenity(area)) ? area+3 : area;
        }
        public int RebuildCost(int area)=>BaseCost(area)*Plan.rebuildMultiplier;
        public string Damage(int area) => State.districts[area].AmenityDown ?
            (area==2 ? "civic.rideBroken" : "civic.festivalBroken") : "civic.damage"+area;
        public string RepairHint(int area) => State.districts[area].AmenityDown ?
            (area==2 ? "civic.fixRide" : "civic.fixFestival") : "civic.fix"+area;
        public int RepairCost(int area) => BaseCost(area)*(State.districts[area].ruined ? Plan.rebuildMultiplier : 1);
        int BaseCost(int area) => RiskTarget(area)>=ResidentState.Areas ?
            (area==2 ? Plan.carouselCost : Plan.festivalRepairCost) : Plan.Cost(area);

        public void Resume(long now, BottleField field)
        {
            int seconds = State.Elapsed(Plan, now);
            Draw();
            if (seconds <= 0) return;
            field.Tick(seconds);
            park.Refill(seconds);
            yard.Refill(seconds);
            RefillUnmonitored(seconds,field);
            Draw();
            if (Open == 0) return;
            AwaySeconds = seconds;
            Earnings = 0;
            Collected = State.Away(Plan, Open, seconds, model.Has(Upgrade.Assistant),
                kind => Earnings += model.Price(kind,model.Buyer(kind) ?? Kiosk.Residential), Amenities,model.RecoveryMultiplier,model.HelperMultiplier);
            if (Collected > 0) model.SellAssistantBatch(Collected,Earnings);
            Report = seconds >= Plan.reportSeconds;
            Draw();
        }

        void Draw()
        {
            for (int i = 0; i < Spawning; i++)
            {
                int mask = State.districts[i].litter;
                if (shown[i] == mask) continue;
                shown[i] = mask;
                for (int j = 0; j < Plan.litterSlots; j++)
                    litter[i,j].gameObject.SetActive((mask & (1 << j)) != 0);
            }
        }

        public Transform NearestGround(int area, Vector3 position, float radius, Cargo? kind)
        {
            Transform result = null;
            float best = radius*radius;
            for (int j = 0; j < Plan.litterSlots; j++)
            {
                var item = litter[area,j];
                if (!item.gameObject.activeSelf || (kind.HasValue && Plan.Kind(j) != kind.Value)) continue;
                float distance = (position-item.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                result = item;
            }
            return result;
        }

        public Cargo Kind(Transform item)
        {
            for (int j = 0; j < Plan.litterSlots; j++)
                if (litter[0,j] == item) return Plan.Kind(j);
            throw new System.ArgumentException("Unknown street item.",nameof(item));
        }

        public bool TakeGround(int area, Transform item)
        {
            for (int j = 0; j < Plan.litterSlots; j++)
            {
                if (item != litter[area,j]) continue;
                bool taken = State.districts[area].Sweep(1 << j);
                Draw();
                if(taken) RecordPickup(area);
                return taken;
            }
            return false;
        }

        public bool TryCollect(BottleField field)
        {
            float radius = park.Open && park.Vacuum ? model.Radius : city.config.pickupRadius;
            float best = radius * radius;
            int area = -1, slot = -1;
            for (int i = 0; i < Spawning; i++)
            for (int j = 0; j < Plan.litterSlots; j++)
            {
                var item = litter[i,j];
                if (!item.gameObject.activeSelf || !model.CanPickUp(Plan.Kind(j))) continue;
                float distance = (city.worker.position-item.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                area = i;
                slot = j;
            }
            if (area < 0 || !State.districts[area].Sweep(1 << slot)) return false;
            Draw();
            RecordPickup(area);
            field.Release(litter[area,slot]);
            model.Add(Plan.Kind(slot));
            return true;
        }

        public DistrictRequests Requests=>yard.State.requests;
        readonly ITimeProvider clock;
        public long Now => clock.UnixSeconds;
        public bool RefreshRequests(long now)
        {
            var s=yard.State;
            var f=s.factory;
            bool molding=f.moldPaid>=city.config.factory.moldCost;
            bool changed=false;
            for(int i=0;i<DistrictRequests.Areas;i++){
                bool unlocked=i switch {
                    0=>park.Open && model.Cleaned>=model.Total,
                    1=>park.Running,
                    2=>yard.Active && yard.Built && s.Clean==yard.Total,
                    3=>market.Open && market.Clear && molding,
                    4=>market.Open && market.Clear && IndustryOpen,
                    5=>s.salvageOpen,
                    6=>s.airportRestored,
                    _=>false
                };
                if(unlocked) changed|=Requests.Issue(i,Plan.requests,i==2?yard.Hired:molding,now);
            }
            if(changed) model.ParkChanged();
            return changed;
        }

        void RecordPickup(int area)
        {
            if(area<2) Requests.Record(area==0?RequestKind.Street:RequestKind.Park);
        }

        public event System.Action Serviced;
        public event System.Action RepairFinished;
        public float RepairDistance {
            get {
                if(Target<0) return float.PositiveInfinity;
                var pos=city.worker.position;
                pos.y=0;
                return Vector3.Distance(pos,Site(Target));
            }
        }

        public int CleanupArea { get; private set; } = -1;
        public void TrackLitter(int area) => CleanupArea = area;
        public void GuideLitter(ref Vector3 target,ref string hint)
        {
            if (CleanupArea<0) return;
            var item = NearestGround(CleanupArea,city.worker.position,float.PositiveInfinity,null);
            if (!item || State.districts[CleanupArea].broken) { CleanupArea=-1; return; }
            if (model.Full) return;
            target = item.position;
            hint = model.AutoPickup ? "gear.clean" : "pickup.resume";
        }

        public void Select(int i)
        {
            CleanupArea = -1;
            Target = i;
            Work = 0;
        }

        public bool Service(int i)
        {
            if (i < 0 || i >= Open) return false;
            var d = State.districts[i];
            if (!d.broken) return false;
            int cost = RepairCost(i);
            if (model.Cash < cost) return false;
            model.Pay(cost,d.ruined?"rebuild":"repair");
            d.Repair(Plan);
            if (Target == i) Select(-1);
            Draw();
            model.ParkChanged();
            Serviced?.Invoke();
            return true;
        }

        public void Tick(float dt, bool driving, System.Func<int,bool> ready, BottleField field)
        {
            RefillUnmonitored(dt,field);
            int count = Open;
            if (count == 0) { Draw(); return; }
            bool changed = State.Advance(Plan, count, dt, ready, Amenities,model.RecoveryMultiplier);
            var pos = city.worker.position;
            pos.y = 0;
            // During unloading the driver cannot leave the cab. The truck is already at the repair site.
            bool docked = driving && yard.State.factory.delivery.phase == Trip.Unloading;
            if (driving && (!docked || Target != 3 || State.districts[3].AmenityDown)) Work = 0;
            for (int i = 0; i < count; i++)
            {
                var d = State.districts[i];
                bool inReach = driving ? docked && i == 3 && d.EnterpriseDown : Vector3.Distance(pos, Site(i)) <= Plan.repairRadius;
                if (d.broken && inReach)
                {
                    if (Target != i) Select(i);
                    Work = d.ruined ? (d.rebuildWork+=dt) : Work+dt;
                    if (Work >= Duration(i))
                    {
                        d.Repair(Plan);
                        Select(-1);
                        RepairFinished?.Invoke();
                        changed = true;
                    }
                }
                else if (Target == i) Work = 0;
            }
            Draw();
            if (changed) model.ParkChanged();
        }
    }
}
