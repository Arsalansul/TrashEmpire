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
            // Sample the shared header and one row from the original 1536 x 1024 artwork.
            const int header=114, split=544;
            int start=boosters?header:split;
            int height=header+(boosters?split:1024)-start;
            var panel=ui.Rect(overlay,boosters?"Boosters":"Store",HudFactory.Center,0,0,1536,height);
            panel.localScale=Vector3.one*Mathf.Min(.62f,overlay.rect.width/1580,overlay.rect.height/(height+46));
            var texture=Resources.Load<Texture2D>("StorePanel");
            void Slice(int source,int dest,int h){
                var image=ui.Rect(panel,"Art",HudFactory.Center,0,height*.5f-dest-h*.5f,1536,h).gameObject.AddComponent<RawImage>();
                image.texture=texture;
                image.uvRect=new Rect(0,1-(source+h)/1024f,1,h/1024f);
                image.raycastTarget=false;
            }
            Slice(0,0,header);
            Slice(start,header,height-header);
            float Y(float y)=>height*.5f-y+(y>header?start-header:0);
            void Label(string value,float x,float y,float w,float h,int font){
                var label=ui.Label(panel,value,x-768,Y(y),w,h,font);
                var shadow=label.gameObject.AddComponent<Shadow>();
                shadow.effectDistance=new Vector2(0,-4);
                shadow.effectColor=new Color(0,0,.1f,.68f);
            }
            void Hit(float x,float y,float w,float h,UnityEngine.Events.UnityAction click,bool enabled){
                if(!enabled){
                    // The active button is painted into StorePanel. Cover it completely.
                    ui.Icon(panel,Glyph.Plate,x-768,Y(y),w+24,h+14);
                    return;
                }
                var rect=ui.Button(panel,HudFactory.Center,x-768,Y(y),w,h,click);
                rect.GetComponent<Image>().color=Color.clear;
            }
            Label(text.Format("cash",model.Cash),294,52,330,88,62);
            Label(text[boosters?"boost.title":"store.title"],768,50,590,98,80);
            Hit(1462,53,122,100,Close,true);
            var p=store.Plan;
            int first=boosters?0:3;
            for(int i=first;i<first+3;i++){
                int id=i;
                bool boost=i<3;
                float x=265+503*(i%3);
                Label(text["store.item"+i],x,boost?154:582,465,68,i==5?43:52);
                string desc=boost ? text.Format("store.boost",p.Factor(i),p.seconds/60f) :
                    text.Format(i==5?"store.bundle":"store.amount",p.Coins(i));
                Label(desc,x,boost?407:867,457,54,39);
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
                int y=boost?477:942;
                Hit(x,y,397,86,()=>ConfirmItem(id),enabled);
                Label(price??text["store.off"],x,y,363,72,47);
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
