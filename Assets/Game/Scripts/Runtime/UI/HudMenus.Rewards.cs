using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed partial class HudMenus
    {
        Text rewardClock;

        void UpdateRewardClock(long now)
        {
            var state=yard.State.rewards;
            if(state.DailyReady(model,now)){
                Close();
                Rewards();
                return;
            }
            var left=System.TimeSpan.FromSeconds(state.nextDay-now);
            rewardClock.text=text.Format("rewards.next",left.ToString(@"hh\:mm\:ss"));
        }

        public void Rewards()
        {
            var state=yard.State.rewards;
            string earned=state.rank==0 ? text["rewards.title"] :
                text["rewards.title"]+" · "+text[state.rank==1?"rewards.bronze":state.rank==2?"rewards.silver":"rewards.gold"]+" "+state.rank;
            var card=Districts(earned);
            var p=model.Config.rewards;
            long now=CityUpkeep.Now;
            bool ready=state.DailyReady(model,now);
            int today=ready ? state.day : (state.day+CityRewards.Days-1)%CityRewards.Days;
            for(int i=0;i<CityRewards.Days;i++){
                var tile=ui.Icon(card,i==today?Glyph.Blue:Glyph.Plate,(i-3)*111,95,106,108);
                bool claimed=i<today || i==today && !ready;
                ui.Label(tile.transform,text.Format("rewards.day",i+1),0,32,100,30,18);
                ui.Icon(tile.transform,Glyph.Coin,0,1,34,34);
                ui.Label(tile.transform,claimed?text["rewards.taken"]:text.Format("cash",p.Daily(i)),0,-31,100,29,18)
                    .color=claimed ? Mint : Gold;
            }
            ui.Label(card,text["rewards.keep"],-148,7,462,50,18);
            if(ready){
                var claim=ui.Button(card,HudFactory.Center,235,6,282,54,()=>{
                    if(!state.ClaimDay(model,CityUpkeep.Now)) return;
                    Close();
                    Rewards();
                });
                ui.Label(claim,text.Format("jobs.claim",p.Daily(today)),0,0,272,48,21);
            } else {
                rewardClock=ui.Label(card,"",235,6,298,48,18);
                rewardClock.color=Gold;
                UpdateRewardClock(now);
            }
            if(!yard.State.airportRestored){
                ui.Label(card,text["rewards.lock"],0,-111,696,112,23).color=Gold;
                return;
            }
            var t=p.Terms(state.rank);
            string title=text[state.rank==0?"rewards.bronze":state.rank==1?"rewards.silver":"rewards.gold"];
            ui.Label(card,text.Format("rewards.rank",state.rank+1,title),0,-48,730,40,23).color=Gold;
            void Goal(int i,string key,int value,int target)
            {
                var row=ui.Icon(card,Glyph.Plate,i%2==0?-198:198,-90-i/2*45,388,44).rectTransform;
                ui.Label(row,text[key],-49,0,270,38,18);
                ui.Label(row,Mathf.Min(value,target)+"/"+target,131,0,104,38,19).color=value>=target ? Mint : Gold;
            }
            Goal(0,"jobs.Trip",state.trips,t.trips);
            Goal(1,"jobs.Cars",state.cars,t.cars);
            Goal(2,"jobs.Flight",state.flights,t.flights);
            Goal(3,"rewards.requests",state.requests,t.requests);
            var rank=ui.Button(card,HudFactory.Center,0,-193,464,56,()=>{
                if(!state.ClaimRank(model,yard.State.airportRestored)) return;
                Close();
                Rewards();
            });
            rank.GetComponent<Button>().interactable=state.Ready(t);
            ui.Label(rank,text.Format("rewards.promote",t.payout),0,0,444,48,21);
        }
    }
}
