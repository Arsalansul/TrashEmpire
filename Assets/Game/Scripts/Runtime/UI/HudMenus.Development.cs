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
                var tab=ui.Button(card, UiId.HudMenus_DrawDevelopment_Tab, ()=>{
                    category=section;
                    Close();
                    Catalog(CatalogTab.Develop);
                }, glyph: i==category ? Glyph.Blue : Glyph.Plate, x: (i-1)*258);
                ui.Label(tab, UiId.HudMenus_DrawDevelopment_Devgroup, text["dev.group"+i]);
            }
            int start=category==0?0:category==1?4:7;
            for(int i=0;i<(category==0?4:3);i++){
                var id=(Investment)(start+i);
                int level=state.Level(id);
                var row=ui.Icon(card, UiId.HudMenus_DrawDevelopment_Row, y: 18-79*i).rectTransform;
                ui.Label(row, UiId.HudMenus_DrawDevelopment_Label, text["dev."+id]);
                int gain=plan.Gain(id);
                string effect=category==1 ? ProjectEffect((int)id-4) : text.Format("dev.speed",level*gain);
                ui.Label(row, UiId.HudMenus_DrawDevelopment_Label2, effect).color=Mint;
                ui.Label(row, UiId.HudMenus_DrawDevelopment_Label3, level+"/"+Development.Max).color=Gold;
                string reason=state.Lock(id,yard.State,model);
                if(reason!=null){
                    ui.Label(row, UiId.HudMenus_DrawDevelopment_Label4, text[reason]).color=level==Development.Max?Mint:Color.gray;
                    continue;
                }
                int price=plan.Cost(level);
                var button=ui.Button(row, UiId.HudMenus_DrawDevelopment_Button, ()=>{
                    if(!state.Buy(id,yard.State,model)) return;
                    menuBreak=AdBreak.Shop;
                    Close();
                    Catalog(CatalogTab.Develop);
                });
                button.GetComponent<Button>().interactable=model.Cash>=price;
                string offer=category==1
                    ? text.Format("dev.points",ProjectPercent((int)id-4)+gain,price)
                    : text.Format("dev.percent",gain,price);
                ui.Label(button, UiId.HudMenus_DrawDevelopment_Label5, offer);
            }
        }
    }
}
