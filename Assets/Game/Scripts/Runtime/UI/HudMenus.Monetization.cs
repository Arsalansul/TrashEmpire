using System;
using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed partial class HudMenus
    {
        AdBreak menuBreak;
        public AdBreak TakeBreak()
        {
            var point=menuBreak;
            menuBreak=AdBreak.None;
            return point;
        }

        public bool OffersDouble(ClaimVideo kind)
        {
#if UNITY_EDITOR
            return store?.ads!=null;
#else
            return store?.ads?.CanDouble(kind)==true;
#endif
        }

        void RewardButtons(RectTransform parent,ClaimVideo kind,int amount,Func<bool> claim,
            Action refresh,float x,float y,float width,float height,string key="jobs.claim")
        {
            bool video=OffersDouble(kind);
            float normal=video ? width*.45f : width;
            float left=x-width*.5f;
            void Finish(){
                Close();
                refresh?.Invoke();
            }
            var take=ui.Button(parent,HudFactory.Center,left+normal*.5f,y,normal,height,()=>{
                if(store?.ads?.Busy==true || !claim()) return;
                // Never follow a declined or skipped rewarded offer with a forced video.
                menuBreak=InterstitialPolicy.AfterClaim(kind,video);
                Finish();
            });
            int font=height<50?17:20;
            ui.Label(take,text.Format(key,amount),0,0,normal-9,height-4,font);

            if(video) VideoButton(parent,kind,amount,claim,Finish,left+normal+6,y,width-normal-6,height);
        }

        void VideoButton(RectTransform parent,ClaimVideo kind,int amount,Func<bool> claim,Action finish,
            float left,float y,float extra,float height)
        {
            int font=height<50?17:20;
            Text caption=null;
            var watch=ui.Button(parent,HudFactory.Center,left+extra*.5f,y,extra,height,()=>{
#if UNITY_EDITOR
                if(store.ads.PreviewDouble(kind,amount,claim)) finish();
#else
                var current=overlay;
                var blocker=ui.Rect(current,"Reward video",HudFactory.Center,0,0,0,0);
                blocker.anchorMin=Vector2.zero;
                blocker.anchorMax=Vector2.one;
                blocker.gameObject.AddComponent<Image>().color=new Color(0,0,0,.65f);
                store.ads.Double(kind,amount,claim,result=>{
                    if(blocker) UnityEngine.Object.Destroy(blocker.gameObject);
                    if(!current || current!=overlay || !IsOpen) return;
                    if(result==AdResult.Rewarded){ finish(); return; }
                    // The original claim remains available even if the SDK fails or the video is skipped.
                    caption.text=text["ads.skip"];
                    caption.transform.parent.GetComponent<Button>().interactable=false;
                });
#endif
            },Glyph.Plate);
#if UNITY_EDITOR
            string label="TEST ×2 · "+text.Format("cash",amount*2);
#else
            string label=text.Format("ads.double",amount*2,amount);
#endif
            caption=ui.Label(watch,label,
                0,0,extra-8,height-4,font);
            caption.color=Gold;
        }

        public void BackhaulReward()
        {
            var trip=delivery.State;
            int number=trip.completed;
            var card=Window(text["catalog.orders"],Glyph.Coin,false);
            ui.Label(card,text.Format("ads.backhaul",trip.unclaimedBackhaul),0,15,510,98,25).color=Gold;
            RewardButtons(card,ClaimVideo.Backhaul,trip.unclaimedBackhaul,
                ()=>trip.ClaimBackhaul(number,model),null,0,-100,528,72);
        }

        public void SalvageReward()
        {
            bool frame=salvage.FrameReward>0;
            int amount=frame ? salvage.FrameReward : salvage.FlightReward;
            var card=Window(text[frame ? "scrap.yard" : "scrap.airport"],Glyph.Coin,false);
            ui.Label(card,text.Format(frame ? "ads.frame" : "ads.contract",amount),0,15,510,98,25).color=Gold;
            RewardButtons(card,frame ? ClaimVideo.Frame : ClaimVideo.Airport,amount,
                frame ? salvage.ClaimFrame : salvage.ClaimFlight,null,0,-100,528,72);
        }

        bool RemovalOption(RectTransform card)
        {
            if(store?.ads==null) return false;
            void Removed() => ui.Label(card,text["ads.removed"],-110,-206,300,60,19).color=Mint;
            if(store.State.noInterstitials){
                Removed();
                return true;
            }
#if UNITY_EDITOR
            RectTransform preview=null;
            preview=ui.Button(card,HudFactory.Center,-110,-206,308,63,()=>{
                if(store.State.noInterstitials || !store.Grant(store.Plan.removeAdsId)) return;
                preview.gameObject.SetActive(false);
                Removed();
            });
            ui.Label(preview,"TEST · "+text["ads.remove"],0,0,290,54,19);
#else
            if(!store.ads.InterstitialsEnabled) return false;
            string id=store.Plan.removeAdsId;
            string price=store.payments.Price(id);
            if(string.IsNullOrEmpty(price)) return false;
            var option=ui.Button(card,HudFactory.Center,-110,-206,308,63,()=>{
                Close();
                var panel=Window(text["ads.remove"],Glyph.Gear);
                var description=ui.Label(panel,text["ads.terms"],0,12,520,110,22);
                var buy=ui.Button(panel,HudFactory.Center,0,-105,438,70,()=>{
                    if(store.payments.Busy || store.State.noInterstitials) return;
                    var current=overlay;
                    store.payments.Buy(id,store,result=>{
                        if(!current || current!=overlay || !IsOpen) return;
                        if(store.State.noInterstitials){Close(); Settings();}
                        else description.text=text[result==PurchaseResult.Cancelled?"store.cancel":"store.failed"];
                    });
                });
                ui.Label(buy,text.Format("store.buy",price),0,0,412,64,25);
            });
            ui.Label(option,text["ads.remove"],0,0,290,50,22);
#endif
            return true;
        }
    }
}
