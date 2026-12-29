using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed partial class HudMenus
    {
        int category;
        void DrawDevelopment(RectTransform card)
        {
            var state=yard.State.development;
            var plan=model.Config.development;
            for(int i=0;i<3;i++){
                int section=i;
                var tab=ui.Button(card,HudFactory.Center,(i-1)*258,89,250,54,()=>{
                    category=section;
                    Close();
                    Catalog(CatalogTab.Develop);
                },i==category ? Glyph.Blue : Glyph.Plate);
                ui.Label(tab,text["dev.group"+i],0,0,238,48,20);
            }
            int start=category==0?0:category==1?4:7;
            for(int i=0;i<(category==0?4:3);i++){
                var id=(Investment)(start+i);
                int level=state.Level(id);
                var row=ui.Icon(card,Glyph.Paper,0,18-79*i,778,76).rectTransform;
                ui.Label(row,text["dev."+id],-149,15,451,36,21);
                int gain=plan.Gain(id);
                string effect=category==1 ? ProjectEffect((int)id-4) : text.Format("dev.speed",level*gain);
                ui.Label(row,effect,-149,-16,451,31,17).color=Mint;
                ui.Label(row,level+"/"+Development.Max,112,0,70,42,20).color=Gold;
                string reason=state.Lock(id,yard.State,model);
                if(reason!=null){
                    ui.Label(row,text[reason],266,0,218,62,18).color=level==Development.Max?Mint:Color.gray;
                    continue;
                }
                int price=plan.Cost(level);
                var button=ui.Button(row,HudFactory.Center,266,0,218,64,()=>{
                    if(!state.Buy(id,yard.State,model)) return;
                    menuBreak=AdBreak.Shop;
                    Close();
                    Catalog(CatalogTab.Develop);
                });
                button.GetComponent<Button>().interactable=model.Cash>=price;
                string offer=category==1
                    ? text.Format("dev.points",ProjectPercent((int)id-4)+gain,price)
                    : text.Format("dev.percent",gain,price);
                ui.Label(button,offer,0,0,204,56,19);
            }
        }
    }
}
