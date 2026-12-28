using System;
using UnityEngine;

namespace TrashEmpire
{
    internal enum RequestKind { Street, Park, Blocks, Bales, Trip, Glass, Crates, Cars, Flight }

    [Serializable]
    public sealed class RequestTerms
    {
        [Min(1)] public int goal, reward;
        public RequestTerms(int goal,int reward){ this.goal=goal; this.reward=reward; }
    }

    [Serializable]
    public sealed class RequestPlan
    {
        [Min(1)] public int cooldownSeconds=240;
        [Min(.1f)] public float attentionSeconds=.9f;
        [Range(0,.2f)] public float attentionScale=.12f;
        public RequestTerms street=new(12,40), park=new(10,60), blocks=new(4,100), bales=new(5,100),
            trip=new(1,200), glass=new(12,150), crates=new(3,150), cars=new(2,500), flight=new(1,800);

        internal RequestTerms Terms(RequestKind kind)=>kind switch {
            RequestKind.Street=>street, RequestKind.Park=>park, RequestKind.Blocks=>blocks,
            RequestKind.Bales=>bales, RequestKind.Trip=>trip, RequestKind.Glass=>glass,
            RequestKind.Crates=>crates, RequestKind.Cars=>cars, _=>flight
        };
    }

    [Serializable]
    internal sealed class DistrictRequest
    {
        public RequestKind kind;
        public int goal, progress, reward;
        public long next;
        public bool Ready=>goal>0 && progress>=goal;
    }

    [Serializable]
    internal sealed class DistrictRequests
    {
        public const int Areas=7;
        public DistrictRequest[] slots=new DistrictRequest[Areas];
        public bool HasReward {
            get {
                foreach(var job in slots) if(job!=null && job.Ready) return true;
                return false;
            }
        }

        public void Record(RequestKind kind,int amount=1)
        {
            if(amount<=0) return;
            foreach(var job in slots)
                if(job!=null && job.goal>0 && job.kind==kind && !job.Ready)
                    job.progress=Math.Min(job.goal,job.progress+amount);
        }

        public bool Issue(int area,RequestPlan plan,bool alternative,long now)
        {
            var job=slots[area]??=new DistrictRequest();
            if(job.goal>0 || now<job.next) return false;
            job.kind=area switch {
                0=>RequestKind.Street, 1=>RequestKind.Park,
                2=>alternative && job.kind!=RequestKind.Blocks ? RequestKind.Blocks : RequestKind.Bales,
                3=>RequestKind.Trip,
                4=>alternative && job.kind==RequestKind.Glass ? RequestKind.Crates : RequestKind.Glass,
                5=>RequestKind.Cars, _=>RequestKind.Flight
            };
            var terms=plan.Terms(job.kind);
            job.goal=Math.Max(1,terms.goal);
            job.reward=Math.Max(1,terms.reward);
            job.next=0;
            job.progress=0;
            return true;
        }

        public bool Claim(int area,ShiftModel model,long now)
        {
            var job=slots[area];
            if(job==null || !job.Ready) return false;
            job.next=now+Math.Max(1,model.Config.residents.requests.cooldownSeconds);
            job.goal=job.progress=0;
            model.ContractIncome(job.reward);
            return true;
        }
    }
}
