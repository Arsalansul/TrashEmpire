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
        readonly Vector3 sale;
        ShiftConfig Config => model.Config;
        readonly Vector3[] path = new Vector3[3];
        State state;
        int waypoint;
        int length;
        float searchDelay;

        public AssistantDriver(Transform actor, IAssistantView view, BottleField field, ShiftModel model, Vector3 sale)
        {
            this.actor = actor;
            this.view = view;
            this.field = field;
            this.model = model;
            this.sale = sale;
        }

        public int ReturnStep => Returning ? waypoint : 0;
        public int Load { get; private set; }
        public Cargo LoadKind { get; private set; }
        public bool Returning => state == State.Returning;

        public void Restore(bool returning, int count = 0, int step = 0, Cargo kind = Cargo.Bottle)
        {
            if (!returning) return;
            LoadKind = kind is Cargo.Cardboard or Cargo.Glass ? kind : Cargo.Bottle;
            SetPath(actor.position);
            waypoint = Mathf.Clamp(step,0,length);
            state = State.Returning;
            Load = Mathf.Clamp(count, 1, Config.assistantCapacity);
            view.SetLoad(Load, Config.assistantCapacity, LoadKind);
        }

        public void Tick(float dt)
        {
            if (state == State.Collecting && (!field.Reserved || !field.Reserved.gameObject.activeSelf)) state = State.Searching;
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
                SetPath(item.position);
                state = State.Collecting;
            }

            bool returning = state == State.Returning;
            Vector3 goal = waypoint < length ? path[returning ? length - 1 - waypoint : waypoint]
                : returning ? sale : field.Reserved.position;
            goal.y = actor.position.y;
            // Stop within reach of the reserved ground item.
            bool reaching = !returning && waypoint == length;
            float reach = reaching ? Mathf.Min(Config.feedback.helperReach,Config.pickupRadius) : Config.arrivalRadius;
            if (!reaching || Vector3.Distance(actor.position,goal)>reach)
                actor.position = Vector3.MoveTowards(actor.position, goal, Config.assistantSpeed * dt);
            if ((goal - actor.position).sqrMagnitude > reach * reach)
            {
                actor.LookAt(goal);
                return;
            }
            if (waypoint < length) { waypoint++; return; }
            waypoint = 0;
            if (returning)
            {
                int count = Load;
                Load = 0;
                model.SellAssistantBatch(count,count * model.Price(LoadKind,Kiosk.Residential));
                LoadKind = Cargo.Bottle;
                view.SetLoad(0, Config.assistantCapacity);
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
                    if (Load >= Config.assistantCapacity) break;
                    item = field.Nearest(actor.position, Config.pickupRadius, kind:LoadKind);
                } while (item);
                view.Pickup();
                view.SetLoad(Load, Config.assistantCapacity, LoadKind);
                state = State.Returning;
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
