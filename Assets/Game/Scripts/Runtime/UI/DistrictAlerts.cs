using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class DistrictAlerts
    {
        internal enum Stage { Safe, Risk, Broken, Urgent, Ruins }
        readonly CityUpkeep city;
        readonly HudMenus menus;
        readonly GameText text;
        readonly ShiftModel model;
        readonly RectTransform card;
        readonly Text title, effect, action;
        readonly (Stage stage,int target)[] shown=new (Stage,int)[ResidentState.Areas];
        int current=-1, lastSecond=-1;
        float left;
        public bool Visible=>card.gameObject.activeSelf;

        public DistrictAlerts(HudFactory ui,Transform play,GameText text,CityUpkeep city,HudMenus menus,ShiftModel model)
        {
            this.city=city;
            this.menus=menus;
            this.text=text;
            this.model=model;
            card=ui.Button(play,HudFactory.Top,0,-209,386,112,Inspect,Glyph.Plate);
            title=ui.Label(card,"",0,35,370,30,21);
            title.color=new Color32(255,154,83,255);
            effect=ui.Label(card,"",0,0,366,43,18);
            action=ui.Label(card,"",0,-36,368,27,18);
            action.color=new Color32(255,222,99,255);
            card.gameObject.SetActive(false);
            text.Changed+=Translate;
        }

        void Translate()=>lastSecond=-1;
        public void Dispose()=>text.Changed-=Translate;

        internal static Stage StageOf(Neighborhood d,ResidentPlan p)
        {
            if(!d.broken) return d.anger>=p.warning && p.AngerRate(d.Count)>0 ? Stage.Risk : Stage.Safe;
            if(d.ruined) return Stage.Ruins;
            return d.brokenSeconds>=p.smokeSeconds ? Stage.Urgent : Stage.Broken;
        }

        internal static string Loss(GameText text,int target,ResidentPlan plan)
        {
            if(target is not (1 or 5 or 6)) return text["risk.loss"+target];
            string growth=plan.amenityReduction==50 ? text["risk.double"] :
                plan.amenityReduction>0 ? text.Format("risk.slow",plan.amenityReduction) : "";
            return text.Format("risk.loss"+target,growth).TrimEnd();
        }

        void Inspect()
        {
            if(current<0 || menus.IsOpen) return;
            if(city.State.districts[current].broken) menus.Repair(current);
            else menus.Risk(current);
            left=0;
        }

        public void Tick()
        {
            if(menus.IsOpen) return;
            var p=city.Plan;
            left-=Time.deltaTime;
            int next=-1;
            Stage priority=Stage.Safe;
            for(int i=0;i<city.Open;i++){
                var d=city.State.districts[i];
                var stage=StageOf(d,p);
                var target=city.RiskTarget(i);
                if(i==current && (stage,target)!=shown[i]) left=0;
                if(stage==Stage.Safe){shown[i]=default;continue;}
                if(d.broken && !d.ruined && model.Tutorial.Enabled && (model.Tutorial.Progress & Lessons.Vandalism)==0){
                    model.Tutorial.Complete(Lessons.Vandalism);
                    shown[i]=(stage,target);
                    menus.Repair(i,true);
                    model.ParkChanged();
                    return;
                }
                if(shown[i]!=(stage,target) && (int)stage>(int)priority){
                    next=i;
                    priority=stage;
                }
            }
            if(left>0 && current>=0 && (int)priority>(int)shown[current].stage){
                shown[current]=default;
                left=0;
            }
            if(left<=0){
                current=next;
                if(Visible!=(current>=0)) card.gameObject.SetActive(current>=0);
                if(current<0) return;
                shown[current]=(priority,city.RiskTarget(current));
                left=p.alertSeconds;
                lastSecond=-1;
            }
            if(current<0) return;
            var (state,id)=shown[current];
            int seconds=city.CollapseIn(current);
            if(seconds==lastSecond) return;
            lastSecond=seconds;
            string name=text["risk.name"+id];
            title.text=text["civic.area"+current]+" · "+(state==Stage.Urgent ? text.Format("risk.urgent",name) : state==Stage.Risk ? text.Format("risk.target",name) :
                state==Stage.Ruins ? text.Format("risk.lost",name) : text[city.Damage(current)]);
            effect.text=Loss(text,id,p);
            action.text=state switch {
                Stage.Risk=>text.Format("risk.prevent",p.critical),
                Stage.Ruins=>text.Format("risk.restore",city.RebuildCost(current)),
                _=>text.Format("risk.prices",city.RepairCost(current),seconds/60,seconds%60,city.RebuildCost(current))
            };
        }
    }
}
