using System;

namespace TrashEmpire
{
    public enum Cargo { Bottle, Flakes, Glass, Cardboard, Block, Bale, SortedGlass, Crate }

    [Serializable]
    internal sealed class Workshop
    {
        public FactoryState factory = new();
        public bool[] cleared;
        public int paid, hired, boxes, flakes, blocks, bales, installed, stock, shipment, waypoint;
        public float remaining, refill;
        public Cargo job;
        public UnityEngine.Vector3 truck;
        public bool returning;

        public int Clean { get { int n = 0; foreach (bool done in cleared) if (done) n++; return n; } }
        public bool NeedsPlastic(PlaygroundPlan p, ShiftModel model) =>
            (installed + blocks + (model.Load == Cargo.Block ? model.Count : 0) + (job == Cargo.Block ? 1 : 0)) * p.inputPerUnit + shipment + flakes < (p.seats + RequiredBlocks(model.Config.factory)) * p.inputPerUnit;

        int RequiredBlocks(FactoryPlan plan)
        {
            if (!plan || factory.moldPaid < plan.moldCost) return 0;
            return Math.Max(0, plan.blocksPerCrate - factory.blocks);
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
                job = Cargo.Bottle;
                changed = true;
            }
            return changed;
        }
    }
}
