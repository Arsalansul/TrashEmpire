using System;

namespace TrashEmpire
{
    public enum Cargo { Bottle, Flakes, Glass, Cardboard, Block, Bale, SortedGlass, Crate }

    internal enum PlasticMode { Auto, Sell, Produce }

    [Serializable]
    internal sealed class Workshop
    {
        public System.Collections.Generic.List<string> purchaseTokens=new();
        public Development development=new();
        public BoostState boosts=new();
        public EconomyJournal journal=new();
        public CityRewards rewards=new();
        public DistrictRequests requests=new();

        public void FinishCar()
        {
            vehicles++;
            requests.Record(RequestKind.Cars);
            if(airportRestored) rewards.cars++;
        }

        public bool ClaimRequest(int area,ShiftModel model,long now)
        {
            if(!requests.Claim(area,model,now)) return false;
            if(airportRestored) rewards.requests++;
            return true;
        }
        public PlasticMode mode;
        public ProjectProgress projects = new();
        public bool haulerHired;
        public float haulSeconds;
        public System.Collections.Generic.List<int> metalQueue;
        public bool aircraftContract;
        public int agreedFlightReward, unclaimedFrame;
        public bool salvageOpen, airportOpen, pendingFrame, airportRestored;
        public bool salvageAnnounced, airportAnnounced;
        public int collectionMask, rareMask;
        public int[] bayDeliveries;
        public int salvageMask, planeMask, vehicles, scrapStep;
        // Zero pending bits also describe legacy deliveries, which were immediate.
        public int airFreightMask, airFreightSection;
        public float airFreightSeconds;
        // One-based so legacy saves can fall back to a representative part.
        public int carriedSection;
        public FactoryState factory = new();
        public bool[] cleared;
        public int paid, hired, boxes, flakes, blocks, bales, installed, stock, shipment, waypoint;
        public float remaining, refill;
        public Cargo job;
        public UnityEngine.Vector3 truck;
        public bool returning;

        public int Clean { get { int n = 0; foreach (bool done in cleared) if (done) n++; return n; } }
        public bool NeedsPlastic(PlaygroundPlan p, ShiftModel model) => mode switch
        {
            PlasticMode.Sell => false,
            PlasticMode.Produce => true,
            _ => MissingPlastic(p,model) > 0
        };

        public int MissingPlastic(PlaygroundPlan p, ShiftModel model)
        {
            int required = Math.Max(0,p.seats-installed);
            var plan = model.Config.factory;
            var order = factory.delivery;
            if (plan && factory.moldPaid >= plan.moldCost && order.phase == Trip.Loading)
            {
                int carried = model.Amount(Cargo.Crate)+factory.Carried(Cargo.Crate);
                int missing = model.Config.delivery.crates-order.loaded-factory.crates-carried;
                required += Math.Max(0,missing*plan.blocksPerCrate-factory.blocks-factory.Carried(Cargo.Block));
            }
            int stock = blocks + model.Amount(Cargo.Block) + (job == Cargo.Block ? 1 : 0);
            return Math.Max(0,(required-stock)*p.inputPerUnit-shipment-flakes);
        }

        public bool Tick(PlaygroundPlan p, float dt)
        {
            bool changed = false;
            while (dt > 0)
            {
                if (remaining <= 0)
                {
                    if (flakes >= p.inputPerUnit) { flakes -= p.inputPerUnit; job = Cargo.Block; }
                    else if (boxes >= p.inputPerUnit) { boxes -= p.inputPerUnit; job = Cargo.Bale; }
                    else break;
                    remaining = p.pressSeconds;
                    changed = true;
                }
                float step = Math.Min(dt, remaining);
                dt -= step;
                remaining -= step;
                if (remaining > 0) break;
                if (job == Cargo.Block) blocks++; else bales++;
                requests.Record(job==Cargo.Block ? RequestKind.Blocks : RequestKind.Bales);
                job = Cargo.Bottle;
                changed = true;
            }
            return changed;
        }
    }
}
