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
            !park.Running ? 1 : !yard.Finished ? 2 : !market.Clear ? 3 : 4;
        public int Target { get; private set; } = -1;
        public float Work { get; private set; }
        public int AwaySeconds { get; private set; }
        public int Earnings { get; private set; }
        public int Collected { get; private set; }
        public bool Report { get; set; }

        [VContainer.Inject]
        public CityUpkeep(CityShift city, ShiftModel model, ParkSession park, Playground yard, MarketSession market)
        {
            this.city = city;
            this.model = model;
            this.park = park;
            this.yard = yard;
            this.market = market;
            var c = city.config;
            sites = new[] { city.crusher, Ground(c.park.valve), c.playground.origin + c.playground.intake,
                c.delivery.Point(c.delivery.route.Length-1) };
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
                    1 => Ground(c.park.paths[j % c.park.paths.Length]),
                    2 => c.playground.origin + Ground(c.playground.piles[j % c.playground.piles.Length]),
                    _ => city.marketPiles[j % city.marketPiles.Length].transform.position
                };
                var item = litter[i,j] = Object.Instantiate(city.bottlePrefab, root);
                pos.y = c.park.litterHeight;
                item.position = pos;
                item.gameObject.SetActive(false);
            }
        }

        static Vector3 Ground(Vector2 p) => new(p.x, 0, p.y);
        public Vector3 Site(int area) => sites[area];

        public void Resume(long now, BottleField field)
        {
            int seconds = State.Elapsed(Plan, now);
            Draw();
            if (seconds <= 0) return;
            field.Tick(seconds);
            park.Refill(seconds);
            yard.Refill(seconds);
            if (Open == 0) return;
            AwaySeconds = seconds;
            Collected = State.Away(Plan, Open, seconds, model.Has(Upgrade.Assistant));
            Earnings = Collected * city.config.salePrice;
            if (Collected > 0) model.SellAssistantBatch(Collected);
            Report = seconds >= Plan.reportSeconds;
            Draw();
        }

        void Draw()
        {
            for (int i = 0; i < Open; i++)
            {
                int mask = State.districts[i].litter;
                if (shown[i] == mask) continue;
                shown[i] = mask;
                for (int j = 0; j < Plan.litterSlots; j++)
                    litter[i,j].gameObject.SetActive((mask & (1 << j)) != 0);
            }
        }

        public event System.Action Serviced;

        public void Select(int i)
        {
            Target = i;
            Work = 0;
        }

        public bool Service(int i)
        {
            if (i < 0 || i >= Open) return false;
            var d = State.districts[i];
            int cost = d.broken ? Plan.Cost(i) : Plan.sweepCost;
            if (model.Cash < cost || (!d.broken && d.litter == 0)) return false;
            model.Pay(cost);
            if (d.broken) d.Repair(Plan);
            else d.Sweep(Plan, -1);
            if (Target == i) Select(-1);
            Draw();
            model.ParkChanged();
            Serviced?.Invoke();
            return true;
        }

        public void Tick(float dt, bool driving, System.Func<int,bool> ready)
        {
            int count = Open;
            if (count == 0) return;
            bool changed = State.Advance(Plan, count, dt, ready);
            var pos = city.worker.position;
            pos.y = 0;
            if (driving) Work = 0;
            for (int i = 0; !driving && i < count; i++)
            {
                var d = State.districts[i];
                if (d.broken && Vector3.Distance(pos, sites[i]) <= Plan.repairRadius)
                {
                    if (Target != i) Select(i);
                    Work += dt;
                    if (Work >= Plan.repairSeconds)
                    {
                        d.Repair(Plan);
                        Select(-1);
                        changed = true;
                    }
                }
                else if (Target == i) Work = 0;
                if (d.litter == 0) continue;
                for (int j = 0; j < Plan.litterSlots; j++)
                    if ((d.litter & (1 << j)) != 0 &&
                        Vector3.Distance(pos, litter[i,j].position) < city.config.pickupRadius)
                        changed |= d.Sweep(Plan, 1 << j);
            }
            Draw();
            if (changed) model.ParkChanged();
        }
    }
}
