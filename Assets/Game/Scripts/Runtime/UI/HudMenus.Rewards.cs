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
            var card=Districts(earned,false);
            var p=model.Config.rewards;
            long now=CityUpkeep.Now;
            bool ready=state.DailyReady(model,now);
            int today=ready ? state.day : (state.day+CityRewards.Days-1)%CityRewards.Days;
            for(int i=0;i<CityRewards.Days;i++){
                var tile=ui.Icon(card, UiId.HudMenus_Rewards_Tile, glyph: i==today?Glyph.Blue:Glyph.Plate, x: (i-3)*111);
                bool claimed=i<today || i==today && !ready;
                ui.Label(tile.transform, UiId.HudMenus_Rewards_Rewardsday, text.Format("rewards.day",i+1));
                ui.Icon(tile.transform, UiId.HudMenus_Rewards_Coin);
                ui.Label(tile.transform, UiId.HudMenus_Rewards_Rewardstaken, claimed?text["rewards.taken"]:text.Format("cash",p.Daily(i)))
                    .color=claimed ? Mint : Gold;
            }
            bool video=ready && OffersDouble(ClaimVideo.Daily);
            ui.Label(card, UiId.HudMenus_Rewards_Rewardskeep, text["rewards.keep"], x: video?-237:-148, width: video?300:462);
            if(ready){
                RewardButtons(card,ClaimVideo.Daily,p.Daily(today),
                    ()=>state.ClaimDay(model,CityUpkeep.Now),Rewards,video?150:235,6,video?464:282,54);
            } else {
                rewardClock=ui.Label(card, UiId.HudMenus_Rewards_RewardClock, "");
                rewardClock.color=Gold;
                UpdateRewardClock(now);
            }
            if(!yard.State.airportRestored){
                ui.Label(card, UiId.HudMenus_Rewards_Rewardslock, text["rewards.lock"]).color=Gold;
                return;
            }
            var t=p.Terms(state.rank);
            string title=text[state.rank==0?"rewards.bronze":state.rank==1?"rewards.silver":"rewards.gold"];
            ui.Label(card, UiId.HudMenus_Rewards_Rewardsrank, text.Format("rewards.rank",state.rank+1,title)).color=Gold;
            void Goal(int i,string key,int value,int target)
            {
                var row=ui.Icon(card, UiId.HudMenus_Rewards_Row, x: i%2==0?-198:198, y: -90-i/2*45).rectTransform;
                ui.Label(row, UiId.HudMenus_Rewards_Label, text[key]);
                ui.Label(row, UiId.HudMenus_Rewards_Label2, Mathf.Min(value,target)+"/"+target).color=value>=target ? Mint : Gold;
            }
            Goal(0,"jobs.Trip",state.trips,t.trips);
            Goal(1,"jobs.Cars",state.cars,t.cars);
            Goal(2,"jobs.Flight",state.flights,t.flights);
            Goal(3,"rewards.requests",state.requests,t.requests);
            if(state.Ready(t))
                RewardButtons(card,ClaimVideo.Rank,t.payout,()=>state.ClaimRank(model,yard.State.airportRestored),
                    Rewards,0,-193,712,56,"rewards.promote");
            else {
                var rank=ui.Icon(card, UiId.HudMenus_Rewards_Rank);
                ui.Label(rank.transform, UiId.HudMenus_Rewards_Rewardspromote, text.Format("rewards.promote",t.payout)).color=Color.gray;
            }
        }
    }
}
