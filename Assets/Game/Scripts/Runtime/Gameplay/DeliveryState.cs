using System;
using UnityEngine;

namespace TrashEmpire
{
    internal enum Trip { Available, Loading, Outbound, Unloading, Returning }

    [Serializable]
    internal sealed class DeliveryState
    {
        public Trip phase;
        public int loaded, completed, waypoint;
        public bool backhaul, offered;
        public int agreedBonus;
        // Legacy pendingBackhaul was already paid and must never become an unpaid claim.
        public int unclaimedBackhaul;

        public bool ClaimBackhaul(int trip, ShiftModel model)
        {
            if(phase!=Trip.Available || trip!=completed || unclaimedBackhaul<=0) return false;
            int amount=unclaimedBackhaul;
            unclaimedBackhaul=0;
            model.ContractIncome(amount);
            return true;
        }

        // Loading saves predating repeat rewards keep their original payout.
        public int Bonus(DeliveryPlan p) => phase == Trip.Available
            ? (completed == 0 ? p.bonus : p.repeatBonus)
            : agreedBonus > 0 ? agreedBonus : p.bonus;
        public float timer, yaw;
        public Vector3 position;

        public bool Driving => phase is Trip.Outbound or Trip.Unloading or Trip.Returning;

        public void Accept(DeliveryPlan p, bool collect)
        {
            if (phase != Trip.Available || unclaimedBackhaul>0) return;
            agreedBonus = Bonus(p);
            backhaul = completed == 0 || collect;
            position = p.Point(0);
            yaw = Quaternion.LookRotation(p.Point(1)-position).eulerAngles.y;
            timer = 0;
            loaded = 0;
            waypoint = 1;
            phase = Trip.Loading;
        }

        public bool Load(DeliveryPlan p, FactoryState factory, ShiftModel model)
        {
            if (phase != Trip.Loading || loaded >= p.crates) return false;
            if (model.Carries(Cargo.Crate))
            {
                loaded++;
                model.Remove(Cargo.Crate);
            }
            else if (factory.crates > 0)
            {
                factory.crates--;
                loaded++;
                model.ParkChanged();
            }
            else return false;
            return true;
        }

        public bool Depart(DeliveryPlan p)
        {
            if (phase != Trip.Loading || loaded != p.crates) return false;
            phase = Trip.Outbound;
            return true;
        }

        public void Arrive(DeliveryPlan p, Workshop yard, ShiftModel model)
        {
            if (!Driving || waypoint < 0 || waypoint >= p.route.Length || position != p.Point(waypoint)) return;
            if (phase == Trip.Outbound && waypoint == p.route.Length-1)
            {
                phase = Trip.Unloading;
                timer = p.loadingSeconds;
                model.ParkChanged();
            }
            else if (phase == Trip.Returning && waypoint == 0)
            {
                int arrivalBonus = Bonus(p);
                phase = Trip.Available;
                if (model.Residents.districts[3].AmenityDown && yard.projects.Remaining(completed)>0)
                    yard.projects.festivalEnd++;
                completed++;
                if(yard.airportRestored) yard.rewards.trips++;
                yard.requests.Record(RequestKind.Trip);
                model.Tutorial.Complete(Lessons.Freight);
                if (backhaul)
                {
                    yard.boxes += p.cardboard;
                    yard.factory.pendingGlass += p.glass;
                    unclaimedBackhaul=arrivalBonus;
                }
                model.ParkChanged();
            }
            else if (phase is Trip.Returning or Trip.Outbound)
                waypoint += phase == Trip.Returning ? -1 : 1;
        }

        public void Unload(DeliveryPlan p, ShiftModel model, float dt)
        {
            if (phase != Trip.Unloading || !model.Operational(3)) return;
            timer -= dt;
            while (timer <= 0 && loaded > 0)
            {
                timer += p.loadingSeconds;
                loaded--;
                if (loaded == 0)
                {
                    phase = Trip.Returning;
                    waypoint = p.route.Length - 2;
                }
                model.ContractIncome(model.DeliveryPrice);
            }
        }
    }
}
