using UnityEngine;

namespace TrashEmpire
{
    internal sealed class MarketSession
    {
        readonly CityShift city;
        readonly ShiftModel model;
        readonly Playground yard;
        readonly int[] removed;
        readonly BoxCollider[] piles;
        ShiftConfig Config => model.Config;
        Vector3 Player => city.worker.position;
        public bool Open => yard.Finished;
        public bool Inside => Player.z >= Config.passageEnd;
        public int Clean { get; private set; }
        public int Total { get; }
        public bool Clear => Clean == Total;
        public int[] Capture() => (int[])removed.Clone();
        float delay;

        [VContainer.Inject]
        public MarketSession(CityShift city, ShiftModel model, Playground yard)
        {
            this.city = city;
            this.model = model;
            this.yard = yard;
            piles = city.marketPiles;
            removed = new int[piles.Length];
            foreach (var pile in piles) Total += pile.transform.childCount;
        }

        public void Restore(int[] saved)
        {
            Clean = 0;
            for (int i = 0; i < piles.Length; i++)
            {
                int size = piles[i].transform.childCount;
                removed[i] = saved != null && i < saved.Length ? Mathf.Clamp(saved[i],0,size) : 0;
                Clean += removed[i];
                for (int j = 0; j < size; j++)
                    piles[i].transform.GetChild(j).gameObject.SetActive(j < size - removed[i]);
                piles[i].enabled = removed[i] < size;
            }
        }

        public int Closest()
        {
            int best = -1;
            float distance = float.MaxValue;
            for (int i = 0; i < piles.Length; i++)
            {
                if (!piles[i].enabled) continue;
                float d = (Player - piles[i].ClosestPoint(Player)).sqrMagnitude;
                if (d < distance) { best = i; distance = d; }
            }
            return best;
        }

        public int Left(int i) => piles[i].transform.childCount - removed[i];

        public bool Tick(float dt)
        {
            delay -= dt;
            if (!Open || !Inside || delay > 0) return false;
            if (Vector3.Distance(Player, city.marketSale.position) < Config.marketSaleRadius)
            {
                if (model.Count == 0) return false;
                model.Sell(false,Kiosk.Market);
                delay = Config.saleInterval;
                return false;
            }
            if (Clear || !model.CanCarry(Cargo.Cardboard)) return false;
            int i = Closest();
            if (i < 0 || Vector3.Distance(Player, piles[i].ClosestPoint(Player)) > Config.park.suctionRadius)
                return false;
            removed[i]++;
            Clean++;
            piles[i].transform.GetChild(Left(i)).gameObject.SetActive(false);
            piles[i].enabled = Left(i) > 0;
            model.Add(Cargo.Cardboard);
            delay = Config.pickupInterval;
            return true;
        }

        public Vector3 Guide(out string hint)
        {
            if (!Inside)
            {
                hint = "trade.go";
                if (Player.x < -Config.halfWidth)
                    return new Vector3(-Config.halfWidth + Config.passageHalfWidth,0,Config.playground.origin.z);
                return new Vector3(0,0,Player.z < Config.passageStart && Mathf.Abs(Player.x) > Config.passageHalfWidth
                    ? Config.passageStart : Config.marketTarget);
            }
            if (model.Count > 0 && (Clear || model.Full || model.Load != Cargo.Cardboard ||
                Vector3.Distance(Player,city.marketSale.position) < Config.marketSaleRadius))
            {
                hint = "trade.sell";
                return city.marketSale.position;
            }
            int i = Closest();
            hint = i < 0 ? "trade.done" : "trade.collect";
            return i < 0 ? Player : piles[i].transform.position;
        }
    }
}
