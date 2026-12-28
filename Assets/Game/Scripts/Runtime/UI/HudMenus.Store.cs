using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed partial class HudMenus
    {
        readonly StoreService store;

        public void Store()
        {
            Open();
            overlay.gameObject.AddComponent<Image>().color=new Color(.01f,.02f,.09f,.72f);
            var panel=ui.Rect(overlay,"Store",HudFactory.Center,0,0,1536,1024);
            panel.localScale=Vector3.one*Mathf.Min(.62f,overlay.rect.width/1580,overlay.rect.height/1070);
            var art=panel.gameObject.AddComponent<RawImage>();
            art.texture=Resources.Load<Texture2D>("StorePanel");
            void Label(string value,float x,float y,float w,float h,int font){
                var label=ui.Label(panel,value,x-768,512-y,w,h,font);
                var shadow=label.gameObject.AddComponent<Shadow>();
                shadow.effectDistance=new Vector2(0,-4);
                shadow.effectColor=new Color(0,0,.1f,.68f);
            }
            void Hit(float x,float y,float w,float h,UnityEngine.Events.UnityAction click,bool enabled){
                var rect=ui.Button(panel,HudFactory.Center,x-768,512-y,w,h,click);
                rect.GetComponent<Image>().color=enabled?Color.clear:new Color(.04f,.04f,.16f,.48f);
                rect.GetComponent<Button>().interactable=enabled;
            }
            Label(text.Format("cash",model.Cash),294,52,330,88,62);
            Label(text["store.title"],768,50,590,98,80);
            Hit(1462,53,122,100,Close,true);
            var p=store.Plan;
            for(int i=0;i<6;i++){
                int id=i;
                bool boost=i<3;
                float x=265+503*(i%3);
                Label(text["store.item"+i],x,boost?154:582,465,68,i==5?43:52);
                string desc=boost ? text.Format("store.boost",p.Factor(i),p.seconds/60f) :
                    text.Format(i==5?"store.bundle":"store.amount",p.Coins(i));
                Label(desc,x,boost?407:867,457,54,39);
                string price=boost ? text.Format("cash",p.Cost(i)) : store.payments.Price(p.Id(i));
                bool enabled=boost ? model.Cash>=p.Cost(i) : !store.payments.Busy && !string.IsNullOrEmpty(price);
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
            var info=ui.Label(panel,text["store.info"+i],0,12,520,112,23);
            var confirm=ui.Button(panel,HudFactory.Center,0,-105,422,70,()=>{
                if(boost){
                    store.BuyBoost(i);
                    Close();
                    Store();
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
        }
    }
}
