using System;

namespace TrashEmpire
{
    [Serializable]
    internal sealed class FactoryState
    {
        public int sortingPaid, workerPaid, moldPaid;
        public int waypoint;
        public int glass, sorted, transit, blocks, crates, made;
        public float sortElapsed, moldElapsed;
        public UnityEngine.Vector3 workerPosition;

        public bool Advance(FactoryPlan p, float seconds)
        {
            bool changed = false;
            if (sortingPaid >= p.sortingCost && sorted < p.capacity && glass > 0)
            {
                sortElapsed += seconds;
                while (sortElapsed >= p.sortSeconds * .999999f && sorted < p.capacity && glass > 0)
                {
                    sortElapsed = Math.Max(0,sortElapsed - p.sortSeconds);
                    glass--;
                    sorted++;
                    changed = true;
                }
                if (glass == 0 || sorted == p.capacity) sortElapsed = 0;
            }
            if (moldPaid >= p.moldCost && crates < p.capacity && blocks >= p.blocksPerCrate)
            {
                moldElapsed += seconds;
                while (moldElapsed >= p.moldSeconds && crates < p.capacity && blocks >= p.blocksPerCrate)
                {
                    moldElapsed -= p.moldSeconds;
                    blocks -= p.blocksPerCrate;
                    made++;
                    crates++;
                    changed = true;
                }
                if (blocks < p.blocksPerCrate || crates == p.capacity) moldElapsed = 0;
            }
            return changed;
        }
    }
}
