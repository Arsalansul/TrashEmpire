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
            var take=ui.Button(parent, UiId.HudMenus_RewardButtons_Take, ()=>{
                if(store?.ads?.Busy==true || !claim()) return;
                // Never follow a declined or skipped rewarded offer with a forced video.
                menuBreak=InterstitialPolicy.AfterClaim(kind,video);
                Finish();
            }, x: left+normal*.5f, y: y, width: normal, height: height);
            int font=height<50?17:20;
            ui.Label(take, UiId.HudMenus_RewardButtons_Label, text.Format(key,amount), width: normal-9, height: height-4, size: font);

            if(video) VideoButton(parent,kind,amount,claim,Finish,left+normal+6,y,width-normal-6,height);
        }

        void VideoButton(RectTransform parent,ClaimVideo kind,int amount,Func<bool> claim,Action finish,
            float left,float y,float extra,float height)
        {
            int font=height<50?17:20;
            Text caption=null;
            var watch=ui.Button(parent, UiId.HudMenus_VideoButton_Watch, ()=>{
#if UNITY_EDITOR
                if(store.ads.PreviewDouble(kind,amount,claim)) finish();
#else
                var current=overlay;
                var blocker=ui.Rect(current, UiId.HudMenus_VideoButton_Blocker);
                blocker.anchorMin=Vector2.zero;
                blocker.anchorMax=Vector2.one;
                blocker.GetComponent<Image>().color=new Color(0,0,0,.65f);
                store.ads.Double(kind,amount,claim,result=>{
                    if(blocker) UnityEngine.Object.Destroy(blocker.gameObject);
                    if(!current || current!=overlay || !IsOpen) return;
                    if(result==AdResult.Rewarded){ finish(); return; }
                    // The original claim remains available even if the SDK fails or the video is skipped.
                    caption.text=text["ads.skip"];
                    caption.transform.parent.GetComponent<Button>().interactable=false;
                });
#endif
            }, x: left+extra*.5f, y: y, width: extra, height: height);
#if UNITY_EDITOR
            string label="TEST ×2 · "+text.Format("cash",amount*2);
#else
            string label=text.Format("ads.double",amount*2,amount);
#endif
            caption=ui.Label(watch, UiId.HudMenus_VideoButton_Caption, label, width: extra-8, height: height-4, size: font);
            caption.color=Gold;
        }

        public void BackhaulReward()
        {
            var trip=delivery.State;
            int number=trip.completed;
            var card=Window(text["catalog.orders"],Glyph.Coin,false);
            ui.Label(card, UiId.HudMenus_BackhaulReward_Adsbackhaul, text.Format("ads.backhaul",trip.unclaimedBackhaul)).color=Gold;
            RewardButtons(card,ClaimVideo.Backhaul,trip.unclaimedBackhaul,
                ()=>trip.ClaimBackhaul(number,model),null,0,-100,528,72);
        }

        public void SalvageReward()
        {
            bool frame=salvage.FrameReward>0;
            int amount=frame ? salvage.FrameReward : salvage.FlightReward;
            var card=Window(text[frame ? "scrap.yard" : "scrap.airport"],Glyph.Coin,false);
            ui.Label(card, UiId.HudMenus_SalvageReward_Adsframe, text.Format(frame ? "ads.frame" : "ads.contract",amount)).color=Gold;
            RewardButtons(card,frame ? ClaimVideo.Frame : ClaimVideo.Airport,amount,
                frame ? salvage.ClaimFrame : salvage.ClaimFlight,null,0,-100,528,72);
        }

        bool RemovalOption(RectTransform card)
        {
            if(store?.ads==null) return false;
            void Removed() => ui.Label(card, UiId.HudMenus_RemovalOption_Adsremoved, text["ads.removed"]).color=Mint;
            if(store.State.noInterstitials){
                Removed();
                return true;
            }
#if UNITY_EDITOR
            RectTransform preview=null;
            preview=ui.Button(card, UiId.HudMenus_RemovalOption_Preview, ()=>{
                if(store.State.noInterstitials || !store.Grant(store.Plan.removeAdsId)) return;
                preview.gameObject.SetActive(false);
                Removed();
            });
            ui.Label(preview, UiId.HudMenus_RemovalOption_Adsremove, "TEST · "+text["ads.remove"]);
#else
            if(!store.ads.InterstitialsEnabled) return false;
            string id=store.Plan.removeAdsId;
            string price=store.payments.Price(id);
            if(string.IsNullOrEmpty(price)) return false;
            var option=ui.Button(card, UiId.HudMenus_RemovalOption_Option, ()=>{
                Close();
                var panel=Window(text["ads.remove"],Glyph.Gear);
                var description=ui.Label(panel, UiId.HudMenus_RemovalOption_Description, text["ads.terms"]);
                var buy=ui.Button(panel, UiId.HudMenus_RemovalOption_Buy, ()=>{
                    if(store.payments.Busy || store.State.noInterstitials) return;
                    var current=overlay;
                    store.payments.Buy(id,store,result=>{
                        if(!current || current!=overlay || !IsOpen) return;
                        if(store.State.noInterstitials){Close(); Settings();}
                        else description.text=text[result==PurchaseResult.Cancelled?"store.cancel":"store.failed"];
                    });
                });
                ui.Label(buy, UiId.HudMenus_RemovalOption_Storebuy, text.Format("store.buy",price));
            });
            ui.Label(option, UiId.HudMenus_RemovalOption_Adsremove2, text["ads.remove"]);
#endif
            return true;
        }
    }
}
