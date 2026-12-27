using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TrashEmpire
{
    [Serializable]
    internal sealed class ParkState
    {
        public bool[] collected;
        public bool running;
        public float refill;
        public int glass;
    }

    internal sealed class ParkSession
    {
        readonly ShiftModel model;
        readonly CityShift city;
        readonly ParkPlan plan;
        readonly Transform root, water, awning, vacuum, bin;
        readonly Transform[] bottles, stock;
        ParkState state;
        int pending = -1;
        public Transform FountainView => water;
        public int Clean { get; private set; }
        public int Total => bottles.Length;
        public bool Open => model.Has(Upgrade.Park);
        public bool Vacuum => Clean >= plan.paths.Length;
        public bool Running => state.running;
        public bool Inside => Mathf.Abs(city.worker.position.x) < plan.halfSize.x &&
                              Mathf.Abs(city.worker.position.z) < plan.halfSize.y;
        public string Objective => Running ? "park.glass" : Clean == Total ? "park.start" :
            Vacuum ? "park.terrace" : "park.paths";
        internal string ObjectiveHint => Clean == Total ? "park.valve" :
            !model.CanCarry(Cargo.Bottle) ? "park.unload" :
            !model.AutoPickup ? "pickup.resume" :
            !model.AllowsPickup(Cargo.Bottle) ? "pickup.needPlastic" :
            Vacuum ? "park.suck" : "park.walk";

        public int Done => Vacuum ? Clean - plan.paths.Length : Clean;
        public int Goal => Vacuum ? plan.terrace.Length : plan.paths.Length;

        [VContainer.Inject]
        public ParkSession(ShiftModel model, CityShift city, ParkPlan plan)
        {
            this.model = model;
            this.city = city;
            this.plan = plan;
            root = new GameObject("Park activities").transform;
            root.SetParent(city.transform, false);
            water = Object.Instantiate(plan.water, root);
            awning = Object.Instantiate(plan.awning, root);
            vacuum = Object.Instantiate(plan.vacuum, city.worker);
            bin = Object.Instantiate(plan.bin, root);
            bin.localPosition = Point(plan.recycling);
            bottles = new Transform[plan.paths.Length + plan.terrace.Length];
            stock = new Transform[plan.glassCapacity];
            for (int i = 0; i < bottles.Length; i++)
            {
                bottles[i] = Object.Instantiate(city.bottlePrefab, root);
                var pos = i < plan.paths.Length ? plan.paths[i] : plan.terrace[i - plan.paths.Length];
                bottles[i].localPosition = Point(pos) + Vector3.up * plan.litterHeight;
            }
            for (int i = 0; i < stock.Length; i++)
            {
                stock[i] = Object.Instantiate(plan.glass, bin);
                stock[i].localPosition = new Vector3((i - (stock.Length - 1) * .5f) * plan.glassSpacing, plan.stockHeight, 0);
            }
            Restore(null);
        }

        static Vector3 Point(Vector2 p) => new(p.x, 0, p.y);
        public ParkState Capture() => state;

        public void Restore(ParkState saved)
        {
            state = saved ?? new ParkState { refill = plan.glassDelay };
            Array.Resize(ref state.collected, Total);
            Clean = 0;
            for (int i = 0; i < Total; i++)
            {
                if (state.collected[i]) Clean++;
                bottles[i].gameObject.SetActive(!state.collected[i]);
            }
            Refresh();
        }

        bool handsBusy;
        public void SetHandsBusy(bool value)
        {
            if (handsBusy==value) return;
            handsBusy=value;
            vacuum.gameObject.SetActive(Open && Vacuum && !handsBusy);
        }

        public void Refresh()
        {
            root.gameObject.SetActive(Open);
            vacuum.gameObject.SetActive(Open && Vacuum && !handsBusy);
            water.gameObject.SetActive(Running && !model.Residents.districts[1].broken);
            awning.gameObject.SetActive(Clean >= Total * plan.cafeOpens);
            bin.gameObject.SetActive(Running);
            for (int i = 0; i < stock.Length; i++) stock[i].gameObject.SetActive(i < state.glass);
        }

        int Nearest()
        {
            int best = -1;
            float distance = float.MaxValue;
            for (int i = 0; i < Total; i++)
            {
                if (state.collected[i]) continue;
                float d = (bottles[i].position - city.worker.position).sqrMagnitude;
                if (d >= distance) continue;
                best = i;
                distance = d;
            }
            return best;
        }

        public Vector3 Target()
        {
            if (!Inside) return city.worker.position.z > plan.halfSize.y ? -city.gate : city.gate;
            int index = Nearest();
            return index >= 0 ? bottles[index].position : Running ? bin.position : Point(plan.valve);
        }

        internal void Refill(float dt)
        {
            if (Running && model.Operational(1) && state.glass < stock.Length && (state.refill -= dt) <= 0)
            {
                state.glass = stock.Length;
                state.refill = plan.glassDelay;
                model.ParkChanged();
            }
        }

        public void Tick(float dt)
        {
            if (!Open) return;
            Refill(dt);
            if (!Running && Clean == Total && Vector3.Distance(city.worker.position, Point(plan.valve)) < plan.valveRadius)
            {
                state.running = true;
                model.ParkChanged();
            }
        }

        public int TakeGlass(int limit)
        {
            int amount = Math.Min(state.glass, limit);
            state.glass -= amount;
            return amount;
        }

        public bool TryCollect(float dt)
        {
            if (!Open || !Inside || model.Full) return false;
            if (Running)
            {
                if (state.glass <= 0 || !model.CanPickUp(Cargo.Glass) ||
                    Vector3.Distance(city.worker.position, bin.position) > model.Config.pickupRadius) return false;
                state.glass--;
                model.CollectGlass();
                return true;
            }
            if (!model.CanPickUp(Cargo.Bottle)) return false;
            if (pending < 0) pending = Nearest();
            if (pending < 0) return false;
            var item = bottles[pending];
            var target = city.worker.position + Vector3.up;
            if (Vector3.Distance(item.position, city.worker.position) > (Vacuum ? model.Radius : model.Config.pickupRadius))
            {
                pending = -1;
                return false;
            }
            if (Vacuum)
            {
                item.position = Vector3.MoveTowards(item.position, target, model.PullSpeed * dt);
                if (item.position != target) return false;
            }
            state.collected[pending] = true;
            item.gameObject.SetActive(false);
            pending = -1;
            Clean++;
            model.Collect(false, false);
            return true;
        }
    }
}
