using UnityEngine;

namespace TrashEmpire
{
    internal sealed class AssistantDriver
    {
        enum State { Searching, Collecting, Returning }
        readonly Transform actor;
        readonly CollectorView view;
        readonly BottleField field;
        readonly ShiftModel model;
        readonly Vector3 sale;
        ShiftConfig Config => model.Config;
        readonly Vector3[] path = new Vector3[3];
        State state;
        int waypoint;
        int length;

        public AssistantDriver(Transform actor, CollectorView view, BottleField field, ShiftModel model, Vector3 sale)
        {
            this.actor = actor;
            this.view = view;
            this.field = field;
            this.model = model;
            this.sale = sale;
        }

        public bool Returning => state == State.Returning;

        public void Restore(bool returning)
        {
            if (!returning) return;
            SetPath(actor.position);
            state = State.Returning;
            view.SetLoad(1, 1);
        }

        public void Tick(float dt)
        {
            if (state == State.Searching)
            {
                var item = field.Reserve(actor.position);
                if (!item) return;
                SetPath(item.position);
                state = State.Collecting;
            }

            bool returning = state == State.Returning;
            Vector3 goal = waypoint < length ? path[returning ? length - 1 - waypoint : waypoint]
                : returning ? sale : field.Reserved.position;
            goal.y = actor.position.y;
            actor.position = Vector3.MoveTowards(actor.position, goal, Config.assistantSpeed * dt);
            if ((goal - actor.position).sqrMagnitude > Config.arrivalRadius * Config.arrivalRadius)
            {
                actor.LookAt(goal);
                return;
            }
            if (waypoint < length) { waypoint++; return; }
            waypoint = 0;
            if (returning)
            {
                model.Sell(true);
                view.SetLoad(0, 1);
                state = State.Searching;
            }
            else
            {
                model.Collect(field.Take(field.Reserved), true);
                view.Pickup();
                view.SetLoad(1, 1);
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
