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
            actor.position = Vector3.MoveTowards(actor.position, goal, 4 * dt);
            if ((goal - actor.position).sqrMagnitude > .09f)
            {
                actor.LookAt(goal);
                return;
            }
            if (waypoint < length) { waypoint++; return; }
            waypoint = 0;
            if (returning)
            {
                model.Sell(false, true);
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
            // Keep the return route even if taking the last bottle moves it to a bin.
            length = target.z < -8 ? 0 : path.Length;
            float side = target.x < 0 ? -1 : 1;
            path[0] = new Vector3(side * 3, 0, -12.5f);
            path[1] = new Vector3(side * 11.9f, 0, -7);
            path[2] = new Vector3(side * 11.9f, 0, Mathf.Min(target.z, 7));
        }
    }
}
