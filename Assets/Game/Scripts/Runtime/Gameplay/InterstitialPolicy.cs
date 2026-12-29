using System;
using UnityEngine;

namespace TrashEmpire
{
    [Serializable]
    public sealed class InterstitialPlan
    {
        [Min(0)] public float firstSeconds=240, intervalSeconds=120;
        [Min(0)] public float afterVideoSeconds=180, afterPurchaseSeconds=300;
        public bool delivery=true, airport=true, frame=true, district=true, project=true, shop=true;
    }

    internal enum AdBreak { None, Delivery, Airport, Frame, District, Project, Shop }

    internal sealed class InterstitialPolicy
    {
        readonly StoreService store;
        readonly InterstitialPlan plan;

        public InterstitialPolicy(StoreService store,ShiftConfig config)
        {
            this.store=store;
            plan=config.ads.breaks;
        }

        public static AdBreak AfterClaim(ClaimVideo kind,bool offeredVideo)
        {
            if(offeredVideo) return AdBreak.None;
            return kind switch {
                ClaimVideo.Backhaul=>AdBreak.Delivery,
                ClaimVideo.Airport=>AdBreak.Airport,
                ClaimVideo.Frame=>AdBreak.Frame,
                _=>AdBreak.None
            };
        }

        // A missed break expires here. Never interrupt gameplay when a timer or SDK becomes ready.
        public void AtBreak(AdBreak point)
        {
            if(store.payments.Busy || !store.ads.InterstitialsEnabled) return;
            string placement=point switch {
                AdBreak.Delivery when plan.delivery=>"after_delivery",
                AdBreak.Airport when plan.airport=>"after_airport",
                AdBreak.Frame when plan.frame=>"after_frame",
                AdBreak.District when plan.district=>"after_district",
                AdBreak.Project when plan.project=>"after_project",
                AdBreak.Shop when plan.shop=>"after_shop",
                _=>null
            };
            if(placement!=null) store.ads.Interstitial(placement,Ignore);
        }

        static void Ignore(AdResult result) { }
    }
}
