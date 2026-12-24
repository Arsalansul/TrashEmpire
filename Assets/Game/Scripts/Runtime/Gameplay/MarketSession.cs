using UnityEngine;

namespace TrashEmpire
{
    internal sealed class MarketSession
    {
        readonly CityShift city;
        readonly ShiftModel model;
        readonly Playground yard;
        readonly bool[] collected;
        readonly Transform[] parcels;
        readonly BoxCollider[] piles;
        ShiftConfig Config => model.Config;
        Vector3 Player => city.worker.position;
        public bool Open => yard.Finished;
        public bool Inside => Player.x >= Config.salvage.gateX && Player.z >= Config.passageEnd;
        public int Clean { get; private set; }
        public int Total => parcels.Length;
        public bool Clear => Clean == Total;
        public bool[] Capture() => (bool[])collected.Clone();
        public Vector3 Point(int index) => parcels[index].position;
        float delay;

        [VContainer.Inject]
        public MarketSession(CityShift city, ShiftModel model, Playground yard)
        {
            this.city = city;
            this.model = model;
            this.yard = yard;
            piles = city.marketPiles;
            int total = 0;
            foreach (var pile in piles) total += pile.transform.childCount;
            parcels = new Transform[total];
            collected = new bool[total];
            int index = 0;
            foreach (var group in piles)
            {
                group.enabled = false;
                foreach (Transform parcel in group.transform) parcels[index++] = parcel;
                group.gameObject.SetActive(Open);
            }
        }

        public void Refresh()
        {
            bool open = Open;
            foreach (var pile in piles)
                if (pile.gameObject.activeSelf != open) pile.gameObject.SetActive(open);
        }

        public void Restore(int[] legacy, bool[] saved = null)
        {
            Refresh();
            Clean = 0;
            int index = 0;
            for (int i = 0; i < piles.Length; i++)
            {
                int size = piles[i].transform.childCount;
                int taken = legacy != null && i < legacy.Length ? Mathf.Clamp(legacy[i],0,size) : 0;
                for (int j = 0; j < size; j++, index++)
                {
                    bool gone = saved != null && index < saved.Length ? saved[index] : j >= size - taken;
                    collected[index] = gone;
                    if (gone) Clean++;
                    parcels[index].gameObject.SetActive(!gone);
                }
            }
        }

        int Closest()
        {
            int best = -1;
            float distance = float.MaxValue;
            for (int i = 0; i < parcels.Length; i++)
            {
                if (collected[i]) continue;
                float d = (Player - Point(i)).sqrMagnitude;
                if (d >= distance) continue;
                best = i;
                distance = d;
            }
            return best;
        }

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
            if (Clear || !model.CanPickUp(Cargo.Cardboard)) return false;
            int i = Closest();
            if (i < 0 || Vector3.Distance(Player, Point(i)) > Config.park.suctionRadius)
                return false;
            collected[i] = true;
            Clean++;
            parcels[i].gameObject.SetActive(false);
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
            return i < 0 ? Player : Point(i);
        }
    }
}
