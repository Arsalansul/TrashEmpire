using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed partial class HudMenus
    {
        readonly StoreService store;

        RectTransform storeShade;

        internal void FitStoreShade()
        {
            if (!storeShade) return;
            // The panel stays inside the safe area. Only the shade reaches the canvas edges.
            var size = ((RectTransform)root.parent).rect.size;
            storeShade.offsetMin = -Vector2.Scale(root.anchorMin, size);
            storeShade.offsetMax = Vector2.Scale(Vector2.one - root.anchorMax, size);
        }

        public void Store()=>ShowOffers(false);
        public void Boosters()=>ShowOffers(true);

        void ShowOffers(bool boosters)
        {
            Open();
            if(!boosters && store.payments.LoadingCatalog) refreshCatalog=Store;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = Color.clear;
            storeShade = new GameObject("Store shade", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            storeShade.SetParent(overlay, false);
            storeShade.anchorMin = Vector2.zero;
            storeShade.anchorMax = Vector2.one;
            storeShade.GetComponent<Image>().color = new Color(.01f,.02f,.09f,.72f);
            FitStoreShade();
            var panel=ui.Icon(overlay, UiId.HudMenus_ShowOffers_Panel).rectTransform;
            panel.name=boosters?"Boosters":"Store";
            ui.Icon(panel, UiId.HudMenus_ShowOffers_Plate);
            ui.Icon(panel, UiId.HudMenus_ShowOffers_Coin);
            ui.Label(panel, UiId.HudMenus_ShowOffers_Label, text.Format("cash",model.Cash));
            ui.Label(panel, UiId.HudMenus_ShowOffers_Boosttitle, text[boosters?"boost.title":"store.title"]).color=Color.white;
            CloseButton(panel);
            var products=new[]{Glyph.Speed,Glyph.Factory,Glyph.Power,Glyph.Wallet,Glyph.Vault,Glyph.Bundle};
            var p=store.Plan;
            int first=boosters?0:3;
            for(int i=first;i<first+3;i++){
                int id=i;
                bool boost=i<3;
                float x=302*(i%3-1);
                var card=ui.Icon(panel, UiId.HudMenus_ShowOffers_Card, x: x).rectTransform;
                ui.Icon(card, UiId.HudMenus_ShowOffers_Icon, glyph: products[i]);
                ui.Label(card, UiId.HudMenus_ShowOffers_Storeitem, text["store.item"+i]);
                string desc=boost ? text.Format("store.boost",p.Factor(i),p.seconds/60f) :
                    text.Format(i==5?"store.bundle":"store.amount",p.Coins(i));
                ui.Label(card, UiId.HudMenus_ShowOffers_Label2, desc);
                string price=boost ? text.Format("cash",p.Cost(i)) : store.payments.Price(p.Id(i));
                bool enabled=boost ? model.Cash>=p.Cost(i) : !store.payments.Busy && !string.IsNullOrEmpty(price);
                if(i==0 && store.ads?.CanWalk==true){
                    if(!enabled) price=text["ads.video"];
                    enabled=true;
                }
                if(boost && store.State.Left(i)>0){
                    price=text.Format("store.left",Mathf.CeilToInt(store.State.Left(i)));
                    enabled=false;
                }
                if(i==5 && store.State.starter){price=text["rewards.taken"];enabled=false;}
                var buy=enabled ? ui.Button(card, UiId.HudMenus_ShowOffers_Blue, ()=>ConfirmItem(id))
                    : ui.Icon(card, UiId.HudMenus_ShowOffers_Plate2).rectTransform;
                ui.Label(buy, UiId.HudMenus_ShowOffers_Storeoff, price??text["store.off"]);
            }
        }

        void ConfirmItem(int i)
        {
            Close();
            var panel=Window(text["store.item"+i],Glyph.Coin);
            var plan=store.Plan;
            bool boost=i<3;
            string price=boost?text.Format("cash",plan.Cost(i)):store.payments.Price(plan.Id(i));
            bool video=i==0 && store.ads?.CanWalk==true;
            var info=ui.Label(panel, UiId.HudMenus_ConfirmItem_Info, text["store.info"+i], y: video?32:12, height: video?84:112);
            var confirm=ui.Button(panel, UiId.HudMenus_ConfirmItem_Confirm, ()=>{
                if(boost){
                    if(store.BuyBoost(i)) menuBreak=AdBreak.Shop;
                    Close();
                    Boosters();
                    return;
                }
                var current=overlay;
                store.payments.Buy(plan.Id(i),store,result=>{
                    if(!current || current!=overlay || !IsOpen) return;
                    if(result==PurchaseResult.Granted){Close(); Store();}
                    else info.text=text[result==PurchaseResult.Cancelled?"store.cancel":"store.failed"];
                });
            }, y: video?-54:-105);
            ui.Label(confirm, UiId.HudMenus_ConfirmItem_Storebuy, text.Format("store.buy",price));
            if(!video) return;
            confirm.GetComponent<Button>().interactable=model.Cash>=plan.Cost(i);
            var watch=ui.Button(panel, UiId.HudMenus_ConfirmItem_Watch, ()=>{
                var current=overlay;
                var block=ui.Rect(current, UiId.HudMenus_ConfirmItem_Block);
                block.anchorMin=Vector2.zero;
                block.anchorMax=Vector2.one;
                block.GetComponent<Image>().color=new Color(0,0,0,.5f);
                store.ads.WalkVideo(result=>{
                    if(block) Object.Destroy(block.gameObject);
                    if(!current || current!=overlay || !IsOpen) return;
                    Close();
                    Boosters();
                });
            });
            ui.Label(watch, UiId.HudMenus_ConfirmItem_Adswalk, (store.ads.IsTest?"TEST ":"")+text.Format("ads.walk",model.Config.ads.rewardSeconds));
        }
    }
}
