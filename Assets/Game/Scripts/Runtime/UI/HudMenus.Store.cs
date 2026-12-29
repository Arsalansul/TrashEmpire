using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed partial class HudMenus
    {
        readonly StoreService store;

        public void Store()=>ShowOffers(false);
        public void Boosters()=>ShowOffers(true);

        void ShowOffers(bool boosters)
        {
            Open();
            if(!boosters && store.payments.LoadingCatalog) refreshCatalog=Store;
            overlay.gameObject.AddComponent<Image>().color=new Color(.01f,.02f,.09f,.72f);
            var panel=ui.Icon(overlay,Glyph.Plate,0,0,930,450).rectTransform;
            panel.name=boosters?"Boosters":"Store";
            ui.Frame(panel,174,84);
            ui.Icon(panel,Glyph.Plate,-318,174,226,59);
            ui.Icon(panel,Glyph.Coin,-399,174,51,51);
            ui.Label(panel,text.Format("cash",model.Cash),-292,174,158,50,25);
            ui.Label(panel,text[boosters?"boost.title":"store.title"],0,174,444,64,34).color=Color.white;
            CloseButton(panel);
            var products=new[]{Glyph.Speed,Glyph.Factory,Glyph.Power,Glyph.Wallet,Glyph.Vault,Glyph.Bundle};
            var p=store.Plan;
            int first=boosters?0:3;
            for(int i=first;i<first+3;i++){
                int id=i;
                bool boost=i<3;
                float x=302*(i%3-1);
                var card=ui.Icon(panel,Glyph.Paper,x,-40,294,318).rectTransform;
                ui.Icon(card,products[i],0,35,152,152);
                ui.Label(card,text["store.item"+i],0,130,274,48,25);
                string desc=boost ? text.Format("store.boost",p.Factor(i),p.seconds/60f) :
                    text.Format(i==5?"store.bundle":"store.amount",p.Coins(i));
                ui.Label(card,desc,0,-60,270,44,21);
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
                var buy=enabled ? ui.Button(card,HudFactory.Center,0,-115,256,60,()=>ConfirmItem(id))
                    : ui.Icon(card,Glyph.Plate,0,-115,256,60).rectTransform;
                ui.Label(buy,price??text["store.off"],0,0,240,55,23);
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
            var info=ui.Label(panel,text["store.info"+i],0,video?32:12,520,video?84:112,23);
            var confirm=ui.Button(panel,HudFactory.Center,0,video?-54:-105,422,70,()=>{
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
            });
            ui.Label(confirm,text.Format("store.buy",price),0,0,400,60,26);
            if(!video) return;
            confirm.GetComponent<Button>().interactable=model.Cash>=plan.Cost(i);
            var watch=ui.Button(panel,HudFactory.Center,0,-131,460,64,()=>{
                var current=overlay;
                var block=ui.Rect(current,"Ad",HudFactory.Center,0,0,0,0);
                block.anchorMin=Vector2.zero;
                block.anchorMax=Vector2.one;
                block.gameObject.AddComponent<Image>().color=new Color(0,0,0,.5f);
                store.ads.WalkVideo(result=>{
                    if(block) Object.Destroy(block.gameObject);
                    if(!current || current!=overlay || !IsOpen) return;
                    Close();
                    Boosters();
                });
            });
            ui.Label(watch,(store.ads.IsTest?"TEST ":"")+text.Format("ads.walk",model.Config.ads.rewardSeconds),0,0,440,56,23);
        }
    }
}
