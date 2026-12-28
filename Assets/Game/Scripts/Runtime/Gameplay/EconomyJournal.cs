using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrashEmpire
{
    [Serializable]
    internal sealed class EconomyJournal
    {
        [Serializable]
        internal struct Entry
        {
            public string source;
            public int second, delta, balance;
        }
        public List<Entry> recent=new();
        public List<Entry> milestones=new();
        public long earned, spent;
        public float seconds;
        public int reached;

        public void Record(ShiftModel model,string source,int delta,int milestone=0)
        {
            if(!model.Config.trackEconomy) return;
            if(delta>0) earned+=delta;
            else spent-=delta;
            var entry=new Entry {source=source,delta=delta,balance=model.Cash,second=(int)seconds};
            if(milestone!=0){
                reached|=milestone;
                milestones.Add(entry);
            } else {
                recent.Add(entry);
                int excess=recent.Count-Math.Max(1,model.Config.journalSize);
                if(excess>0) recent.RemoveRange(0,excess);
            }
            if(model.Config.logEconomy) Debug.Log("ECONOMY "+JsonUtility.ToJson(entry));
        }

        public void Advance(float dt,ShiftModel model,Playground yard,ParkSession park)
        {
            if(!model.Config.trackEconomy) return;
            seconds+=dt;
            var s=yard.State;
            void Check(int bit,bool done,string label){
                if(done && (reached&bit)==0) Record(model,label,0,bit);
            }
            Check(1,park.Open,"park");
            Check(2,park.Running,"fountain");
            Check(4,yard.Built,"press");
            Check(8,yard.Finished,"market");
            Check(16,s.factory.moldPaid>=model.Config.factory.moldCost,"molder");
            Check(32,s.factory.delivery.completed>0,"first_trip");
            Check(64,s.salvageOpen,"scrapyard");
            Check(128,s.airportOpen,"airport");
            Check(256,s.airportRestored,"restored");
        }
    }
}
