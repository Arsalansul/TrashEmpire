using System;

namespace TrashEmpire
{
    [Serializable]
    internal sealed class FactoryState
    {
        public bool porterHired;
        public Cargo porterCargo;
        public int porterCount;
        public float porterDelay;
        public UnityEngine.Vector3 porterPosition;
        public int Carried(Cargo kind)=>porterCargo==kind ? porterCount : 0;

        public int sortingPaid, workerPaid, moldPaid;
        public DeliveryState delivery = new();
        public int sortedTransit, saleLeg;
        public int waypoint, pendingGlass;
        public int glass, sorted, transit, blocks, crates, made;
        public float sortElapsed, moldElapsed;
        public UnityEngine.Vector3 workerPosition;

        public bool Advance(FactoryPlan p, float seconds,float sortingSpeed=1,float moldingSpeed=1)
        {
            bool changed = false;
            if (pendingGlass > 0 && glass < p.capacity)
            {
                int transfer = Math.Min(p.capacity - glass, pendingGlass);
                pendingGlass -= transfer;
                glass += transfer;
                changed = true;
            }
            if (sortingPaid >= p.sortingCost && sorted < p.SortedCapacity && glass > 0)
            {
                sortElapsed += seconds*sortingSpeed;
                while (sortElapsed >= p.sortSeconds * .999999f && sorted < p.SortedCapacity && glass > 0)
                {
                    sortElapsed = Math.Max(0,sortElapsed - p.sortSeconds);
                    glass--;
                    sorted++;
                    changed = true;
                }
                if (glass == 0 || sorted == p.SortedCapacity) sortElapsed = 0;
            }
            if (moldPaid >= p.moldCost && crates + Carried(Cargo.Crate) < p.capacity && blocks >= p.blocksPerCrate)
            {
                moldElapsed += seconds*moldingSpeed;
                while (moldElapsed >= p.moldSeconds && crates + Carried(Cargo.Crate) < p.capacity && blocks >= p.blocksPerCrate)
                {
                    moldElapsed -= p.moldSeconds;
                    blocks -= p.blocksPerCrate;
                    made++;
                    crates++;
                    changed = true;
                }
                if (blocks < p.blocksPerCrate || crates + Carried(Cargo.Crate) >= p.capacity) moldElapsed = 0;
            }
            return changed;
        }
    }
}
