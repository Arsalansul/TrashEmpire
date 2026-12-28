using UnityEngine;

namespace TrashEmpire
{
    internal interface IAssistantView
    {
        void Pickup();
        void SetLoad(int count, int capacity, Cargo cargo = Cargo.Bottle);
    }

    internal sealed class AssistantDriver
    {
        enum State { Searching, Collecting, Returning }
        readonly Transform actor;
        readonly IAssistantView view;
        readonly BottleField field;
        readonly ShiftModel model;
        readonly Playground production;
        readonly Vector3 crusher;
        readonly Vector3 sale;
        readonly Transform marketSale;
        Kiosk buyer;
        int deliveryStep;
        // Follow the same gates back to the residential collection loop.
        int returnStep;
        ShiftConfig Config => model.Config;
        float Speed => Config.assistantSpeed * model.HelperMultiplier * model.Rate(Investment.Collectors);
        readonly Vector3[] path = new Vector3[3];
        State state;
        int waypoint;
        int length;
        float searchDelay;
        float pickupRemaining;
        bool sellRemainder;

        public AssistantDriver(Transform actor, IAssistantView view, BottleField field, ShiftModel model, Vector3 sale, Transform marketSale = null, Playground production=null, Vector3 crusher=default)
        {
            this.production=production;
            this.crusher=crusher;
            this.actor = actor;
            this.view = view;
            this.field = field;
            this.model = model;
            this.sale = sale;
            this.marketSale = marketSale;
        }

        public int ReturnStep => Returning ? waypoint : 0;
        public int GateStep => returnStep > 0 ? -returnStep : deliveryStep;
        public Kiosk Route => buyer;
        public int Load { get; private set; }
        public Cargo LoadKind { get; private set; }
        public bool Returning => state == State.Returning;

        public void Restore(bool returning, int count = 0, int step = 0, Cargo kind = Cargo.Bottle,
            int gateStep = 0, Kiosk route = Kiosk.Residential)
        {
            buyer = route;
            if (!returning && count <= 0)
            {
                returnStep = Mathf.Clamp(-gateStep,0,2);
                return;
            }
            LoadKind = kind is Cargo.Cardboard or Cargo.Glass ? kind : Cargo.Bottle;
            SetPath(actor.position);
            if (model.Buyer(LoadKind)!=Kiosk.Residential) length=0;
            deliveryStep = Mathf.Clamp(gateStep,0,2);
            waypoint = deliveryStep > 0 ? length : Mathf.Clamp(step,0,length);
            state = State.Returning;
            Load = Mathf.Clamp(count, 1, model.HelperSlots);
            view.SetLoad(Load, model.HelperSlots, LoadKind);
            // Ground litter is restored by CityUpkeep after the driver.
            if (!returning) state = State.Searching;
        }

        Vector3 Gate(Kiosk destination, int step)
        {
            if (destination == Kiosk.Market)
                return new Vector3(0,0,step == 0 ? Config.passageStart : Config.passageEnd);
            var yard = Config.playground;
            return new Vector3(step == 0 ? -Config.halfWidth : yard.origin.x + yard.halfSize.x,
                0,yard.origin.z);
        }

        bool Process => !sellRemainder && production!=null && production.State.factory.porterHired &&
            production.Built && model.Operational(2) &&
            (LoadKind==Cargo.Cardboard && Config.factory.routeCardboard && buyer==Kiosk.Playground ||
             LoadKind==Cargo.Bottle && Config.factory.routeBottles && production.Reserve &&
             model.Operational(0) && model.Has(Upgrade.Crusher) && model.Line.CanLoad);

        Vector3 DropOff()
        {
            var destination = model.Buyer(LoadKind) ?? Kiosk.Residential;
            if (buyer != destination)
            {
                buyer = destination;
                deliveryStep = 0;
            }
            if (buyer == Kiosk.Residential) return Process ? crusher : sale;
            if (deliveryStep < 2) return Gate(buyer,deliveryStep);
            return buyer == Kiosk.Market ? marketSale.position : Config.playground.origin + (Process ? Config.playground.intake : Config.playground.sale);
        }

        void ContinueTrip()
        {
            waypoint = 0;
            // A trip serves one buyer with a single cargo type. Walk directly between local pickups.
            if (Load < model.HelperSlots && field.Reserve(actor.position,Config.assistantSearchRadius,LoadKind))
            {
                length = 0;
                state = State.Collecting;
                return;
            }
            SetPath(actor.position);
            if (model.Buyer(LoadKind)!=Kiosk.Residential) length=0;
            state = State.Returning;
        }

        public void Tick(float dt)
        {
            if (pickupRemaining>0)
            {
                pickupRemaining-=dt;
                if (pickupRemaining>0) return;
                dt=-pickupRemaining;
            }
            if (state == State.Searching && Load>0) ContinueTrip();
            if (state == State.Collecting && (!field.Reserved || !field.Reserved.gameObject.activeSelf))
            {
                if (Load>0) ContinueTrip();
                else state = State.Searching;
            }
            if (returnStep > 0)
            {
                Vector3 gate = Gate(buyer,returnStep-1);
                gate.y = actor.position.y;
                actor.position = Vector3.MoveTowards(actor.position,gate,Speed*dt);
                if (Vector3.Distance(actor.position,gate) <= Config.arrivalRadius) returnStep--;
                else actor.LookAt(gate);
                return;
            }
            if (state == State.Searching)
            {
                searchDelay -= dt;
                if (searchDelay > 0) return;
                var item = field.Reserve(actor.position);
                if (!item)
                {
                    searchDelay = Config.feedback.helperSearchInterval;
                    return;
                }
                // The residential turns lead back to the plastic counter. Cross-district loads
                // approach their own gate instead of detouring through that counter.
                SetPath(item.position);
                if (model.Buyer(field.Kind(item))!=Kiosk.Residential) length=0;
                state = State.Collecting;
            }

            bool returning = state == State.Returning;
            Vector3 goal = waypoint < length ? path[returning ? length - 1 - waypoint : waypoint]
                : returning ? DropOff() : field.Reserved.position;
            goal.y = actor.position.y;
            // Stop within reach of the reserved ground item.
            bool reaching = !returning && waypoint == length;
            float reach = reaching ? Mathf.Min(Config.feedback.helperReach,Config.pickupRadius) : Config.arrivalRadius;
            if (!reaching || Vector3.Distance(actor.position,goal)>reach)
                actor.position = Vector3.MoveTowards(actor.position, goal, Speed * dt);
            if ((goal - actor.position).sqrMagnitude > reach * reach)
            {
                actor.LookAt(goal);
                return;
            }
            if (waypoint < length) { waypoint++; return; }
            if (returning)
            {
                if (buyer != Kiosk.Residential && deliveryStep < 2) { deliveryStep++; return; }
                bool processing=Process;
                if(processing && LoadKind==Cargo.Bottle){
                    while(Load>0 && model.Line.Load()) Load--;
                    view.SetLoad(Load, model.HelperSlots, LoadKind);
                    if(Load>0){ sellRemainder=true; model.ParkChanged(); return; }
                }
                waypoint = 0;
                returnStep = deliveryStep;
                deliveryStep = 0;
                sellRemainder=false;
                int count = Load;
                Load = 0;
                if(processing){
                    if(LoadKind==Cargo.Cardboard) production.State.boxes+=count;
                    model.ParkChanged();
                } else model.SellAssistantBatch(count,count * model.Price(LoadKind,buyer));
                LoadKind = Cargo.Bottle;
                view.SetLoad(0, model.HelperSlots);
                state = State.Searching;
            }
            else
            {
                var item = field.Reserved;
                LoadKind = field.Kind(item);
                do
                {
                    Load++;
                    model.Collect(field.Take(item), true);
                    if (Load >= model.HelperSlots) break;
                    item = field.Nearest(actor.position, Config.pickupRadius, kind:LoadKind);
                } while (item);
                view.Pickup();
                pickupRemaining = Config.motion.pickupDuration;
                view.SetLoad(Load, model.HelperSlots, LoadKind);
                ContinueTrip();
            }
        }

        void SetPath(Vector3 target)
        {
            // Reverse the same route on delivery.
            length = target.z < Config.directRouteLimit ? 0 : path.Length;
            float side = target.x < 0 ? -1 : 1;
            path[0] = new Vector3(side * Config.firstTurn.x, 0, Config.firstTurn.y);
            path[1] = new Vector3(side * Config.secondTurn.x, 0, Config.secondTurn.y);
            path[2] = new Vector3(side * Config.secondTurn.x, 0, Mathf.Min(target.z, Config.lastTurn));
        }
    }
}
