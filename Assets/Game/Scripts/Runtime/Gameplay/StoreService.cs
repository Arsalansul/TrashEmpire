using System;
using UnityEngine;

namespace TrashEmpire
{
    [Serializable]
    public sealed class StorePlan
    {
        [Min(1)] public int walkCost=120, plantCost=180, crewCost=150, seconds=180;
        [Min(1)] public float walk=1.5f, plant=2, crew=1.5f;
        [Min(1)] public int purse=1000, safe=5000, starter=2000;
        public string removeAdsId="remove_interstitials";
        public string purseId="coins_small", safeId="coins_large", starterId="starter";
        public string Id(int i)=>i==3?purseId:i==4?safeId:starterId;
        public int Cost(int i)=>i==0?walkCost:i==1?plantCost:crewCost;
        public int Coins(int i)=>i==3?purse:i==4?safe:starter;
        public float Factor(int i)=>i==0?walk:i==1?plant:crew;
    }

    [Serializable]
    internal sealed class BoostState
    {
        public float walk, plant, crew, activeSeconds, adCooldown;
        public bool starter, noInterstitials;
        public float claimCooldown, interstitialCooldown;
        public void Protect(float seconds)=>interstitialCooldown=Math.Max(interstitialCooldown,seconds);
        public float Left(int i)=>i==0?walk:i==1?plant:crew;
        public void Add(int i,float seconds){
            if(i==0) walk+=seconds;
            else if(i==1) plant+=seconds;
            else crew+=seconds;
        }
        public void Tick(float dt){
            activeSeconds+=dt;
            interstitialCooldown=Math.Max(0,interstitialCooldown-dt);
            claimCooldown=Math.Max(0,claimCooldown-dt);
            adCooldown=Math.Max(0,adCooldown-dt);
            walk=Math.Max(0,walk-dt);
            plant=Math.Max(0,plant-dt);
            crew=Math.Max(0,crew-dt);
        }
    }

    internal sealed class StoreService : IPurchaseInventory
    {
        readonly ShiftModel model;
        public readonly Payments payments;
        public StorePlan Plan=>model.Config.store;
        public BoostState State=>model.Boosts;
        public readonly AdService ads;
        [VContainer.Inject]
        public StoreService(ShiftModel model,Payments payments,AdService ads=null){
            this.ads=ads;
            this.model=model;
            this.payments=payments;
        }
        public bool BuyBoost(int i){
            if(i<0 || i>2 || State.Left(i)>0 || model.Cash<Plan.Cost(i)) return false;
            model.Pay(Plan.Cost(i),"boost_"+i);
            State.Add(i,Plan.seconds);
            model.ParkChanged();
            return true;
        }
        public bool Grant(string id){
            if(string.IsNullOrWhiteSpace(id)) return false;
            if(id==Plan.removeAdsId){
                State.noInterstitials=true;
                State.Protect(model.Config.ads.breaks.afterPurchaseSeconds);
                model.ParkChanged();
                return true;
            }
            for(int i=3;i<=5;i++){
                if(Plan.Id(i)!=id) continue;
                if(i==5){
                    if(State.starter) return false;
                    State.starter=true;
                    for(int k=0;k<3;k++) State.Add(k,Plan.seconds);
                }
                State.Protect(model.Config.ads.breaks.afterPurchaseSeconds);
                model.ContractIncome(Plan.Coins(i),id);
                return true;
            }
            return false;
        }
    }
}
