using System;
using UnityEngine;

namespace TrashEmpire
{
    [Serializable]
    public sealed class RankTerms
    {
        [Min(1)] public int trips, cars, flights, requests, payout;
        public RankTerms(int trips,int cars,int flights,int requests,int payout)
        {
            this.trips=trips;
            this.cars=cars;
            this.flights=flights;
            this.requests=requests;
            this.payout=payout;
        }
    }

    [Serializable]
    public sealed class RewardPlan
    {
        [Min(1)] public int day1=25, day2=40, day3=50, day4=75, day5=100, day6=150, day7=250;
        public RankTerms bronze=new(1,3,1,5,500);
        public RankTerms silver=new(2,5,2,10,1000);
        public RankTerms gold=new(3,8,3,15,1500);
        public RankTerms Terms(int rank)=>rank==0?bronze:rank==1?silver:gold;
        public int Daily(int index)=>index switch {
            0=>day1, 1=>day2, 2=>day3, 3=>day4, 4=>day5, 5=>day6, _=>day7
        };
    }

    [Serializable]
    internal sealed class CityRewards
    {
        public const int Days=7;
        public long nextDay;
        public int day, rank, trips, cars, flights, requests;

        public bool DailyReady(ShiftModel model,long now)=>model.Has(Upgrade.Park) && now>=nextDay;
        public bool ClaimDay(ShiftModel model,long now)
        {
            if(!DailyReady(model,now)) return false;
            int amount=model.Config.rewards.Daily(day);
            nextDay=(now/86400+1)*86400;
            day=(day+1)%Days;
            model.ContractIncome(amount);
            return true;
        }

        public bool Ready(RankTerms t)=>trips>=t.trips && cars>=t.cars && flights>=t.flights && requests>=t.requests;

        public bool ClaimRank(ShiftModel model,bool restored)
        {
            var terms=model.Config.rewards.Terms(rank);
            if(!restored || !Ready(terms)) return false;
            trips-=terms.trips;
            cars-=terms.cars;
            flights-=terms.flights;
            requests-=terms.requests;
            rank++;
            model.ContractIncome(terms.payout);
            return true;
        }
    }
}
