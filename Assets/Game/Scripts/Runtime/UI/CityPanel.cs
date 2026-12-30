using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class CityPanel
    {
        readonly HudFactory ui;
        readonly GameText text;
        readonly ShiftModel model;
        readonly CityUpkeep city;
        readonly HudMenus menus;
        readonly RectTransform button;
        readonly Text caption, threats, breakdowns;
        readonly Image dot;
        readonly int[] order=new int[ResidentState.Areas];
        readonly Camera camera;
        readonly RectTransform[] markers = new RectTransform[ResidentState.Areas];
        readonly Image[] zones = new Image[ResidentState.Areas];
        readonly RepairIndicator repair;
        public RectTransform RepairPanel => repair.Panel;
        public void Dispose()
        {
            city.RepairFinished-=repair.Complete;
            repair.Dispose();
        }
        readonly Color calm = HudFactory.Pine;
        (int area, int level, string locale, int failures,int trend,int risks,int clock,bool broken) last;

        public CityPanel(HudFactory ui, Transform play, GameText text, ShiftModel model, CityUpkeep city, HudMenus menus, Camera camera)
        {
            this.ui = ui;
            this.text = text;
            this.model = model;
            this.city = city;
            this.menus = menus;
            this.camera = camera;
            for (int i = 0; i < markers.Length; i++)
            {
                int index=i;
                zones[i]=ui.Icon(play,Glyph.Circle,0,0,1,1);
                zones[i].transform.SetAsFirstSibling();
                zones[i].gameObject.SetActive(false);
                var badge=markers[i]=ui.Button(play,HudFactory.Center,0,0,54,54,()=>menus.Repair(index),Glyph.Navy);
                badge.GetComponent<Image>().color=HudFactory.Glass;
                ui.Icon(badge,Glyph.Wrench,0,0,39,39);
                badge.gameObject.SetActive(false);
            }
            repair=new RepairIndicator(ui,play,text);
            city.RepairFinished+=repair.Complete;
            button = ui.Button(play,Vector2.one,-116,-155,213,40,()=>Show(false),Glyph.Navy);
            button.GetComponent<Image>().color=HudFactory.Glass;
            dot=ui.Icon(button,Glyph.Circle,-110,0,13,13);
            caption=ui.Label(button,"",10,0,218,32,19);
            threats=ui.Label(button,"",0,0,240,29,18);
            breakdowns=ui.Label(button,"",0,0,240,29,18);
            threats.color=new Color32(255,215,95,255);
            breakdowns.color=new Color32(255,143,126,255);

            button.gameObject.SetActive(false);
        }

        internal static string Percent(int level,int trend)
        {
            if(level<0) return "—";
            return level+"%"+(trend<0 ? "<color=#75FF92>↓</color>" :
                trend>0 ? "<color=#FF655B>↑</color>" : "");
        }


        public void Track(Rect player, Rect bounds, float top, Vector2 feet,bool driving,Vector3 world)
        {
            repair.Place(camera,world);
            repair.Track(city,bounds,top,feet,driving);
            for (int i = 0; i < markers.Length; i++)
            {
                var badge = markers[i];
                if (!zones[i].gameObject.activeSelf) continue;
                var site=city.Site(i);
                var center=camera.WorldToScreenPoint(site);
                var zone=zones[i].rectTransform;
                zone.position=center;
                float diameter=2*city.Plan.repairRadius/zones[i].canvas.scaleFactor;
                zone.sizeDelta=diameter*new Vector2((camera.WorldToScreenPoint(site+camera.transform.right)-center).magnitude,
                    Mathf.Abs(camera.WorldToScreenPoint(site+Vector3.forward).y-center.y));
                if(!badge.gameObject.activeSelf) continue;
                badge.position = camera.WorldToScreenPoint(site + Vector3.up * city.Plan.markerHeight);
                var at=badge.anchoredPosition;
                var extent=badge.rect.size*.5f;
                // Reserve the upper-right HUD column for the map and district summary.
                float summaryBottom=bounds.yMax+button.anchoredPosition.y-button.rect.height*.5f;
                if(at.x-extent.x<bounds.xMax && at.y+extent.y>summaryBottom)
                    at.x=Mathf.Min(at.x,bounds.xMax+button.anchoredPosition.x-button.rect.width*.5f-extent.x-6);
                badge.anchoredPosition=at;
                bool clipped=at.x-extent.x<bounds.xMin || at.x+extent.x>bounds.xMax ||
                    at.y-extent.y<bounds.yMin+115 || at.y+extent.y>top;
                bool overStick=at.x-extent.x<bounds.xMin+190 && at.y-extent.y<bounds.yMin+190;
                if(clipped || overStick){
                    badge.anchoredPosition=new Vector2(-10000,-10000);
                    continue;
                }
                badge.anchoredPosition = RecipeSigns.AvoidPlayer(badge.anchoredPosition, badge.rect.size, player, bounds, top);
            }
        }

        public void AvoidDetail(RectTransform detail,RectTransform play)
        {
            if(!detail) return;
            var occupied=RecipeSigns.PanelBounds(detail,play);
            foreach(var badge in markers){
                if(!badge.gameObject.activeSelf) continue;
                var rect=RecipeSigns.PanelBounds(badge,play);
                if(!occupied.Overlaps(rect)) continue;
                float above=occupied.yMax+rect.height*.5f+6;
                float below=occupied.yMin-rect.height*.5f-6;
                badge.anchoredPosition=new Vector2(rect.center.x,
                    above+rect.height*.5f<play.rect.yMax-140 ? above : below);
            }
        }

        public void Tick(int area)
        {
            int open = city.Open;
            if (button.gameObject.activeSelf != (open > 0)) button.gameObject.SetActive(open > 0);
            if (open == 0) return;
            if (city.Report)
            {
                city.Report = false;
                Show(true);
                return;
            }
            DistrictAlerts.TeachRepair(city,model,menus);
            var summary=Summary(city);
            for (int i=0;i<markers.Length;i++)
            {
                var d=city.State.districts[i];
                bool broken=i<open && d.broken;
                var badge = markers[i];
                bool working=city.Target==i && city.Work>0;
                bool visible=broken && !working;
                if(badge.gameObject.activeSelf!=visible) badge.gameObject.SetActive(visible);
                if(zones[i].gameObject.activeSelf!=broken) zones[i].gameObject.SetActive(broken);
                if(broken) zones[i].color=working ? new Color(0,1,.85f,.16f) : new Color(1,.48f,.03f,.42f);
            }
            int local=area<0 || area>=open ? -1 : Mathf.FloorToInt(city.State.districts[area].anger);
            int direction=area<0?0:city.Trend(area);
            bool brokenHere=local>=0 && city.State.districts[area].broken;
            var key=(area,local,text["civic.title"],summary.failures,direction,summary.risks,summary.clock,brokenHere);
            if(last==key) return;
            last=key;
            DrawSummary(local<0 ? text["civic.title"] : text["civic.area"+area]+" · "+Percent(local,direction),
                brokenHere ? breakdowns.color : local>=city.Plan.warning ? threats.color :
                local<0 ? Color.white : new Color32(99,248,159,255),summary.risks,summary.failures,summary.clock);
        }

        static bool AtRisk(CityUpkeep city,int i) =>
            !city.State.districts[i].broken && city.State.districts[i].anger>=city.Plan.warning && city.Trend(i)>0;

        static bool Working(CityUpkeep city,int i) => city.Target==i && city.Work>0;

        internal static (int risks,int failures,int clock) Summary(CityUpkeep city)
        {
            int risks=0,failures=0,clock=-1;
            for(int i=0;i<city.Open;i++){
                if(Working(city,i)) continue;
                var d=city.State.districts[i];
                if(!d.broken){
                    if(AtRisk(city,i)) risks++;
                    continue;
                }
                failures++;
                if(d.ruined) continue;
                int left=city.CollapseIn(i);
                if(clock<0 || left<clock) clock=left;
            }
            return (risks,failures,clock);
        }

        void DrawSummary(string title,Color color,int risks,int failures,int clock)
        {
            int extra=(risks>0?1:0)+(failures>0?1:0);
            float y=extra*14;
            button.sizeDelta=new Vector2(252,40+2*y);
            button.anchoredPosition=new Vector2(-136,-155-y);
            dot.color=color;
            dot.rectTransform.anchoredPosition=new Vector2(-110,y);
            caption.rectTransform.anchoredPosition=new Vector2(10,y);
            caption.color=Color.white;
            caption.text=title;
            threats.gameObject.SetActive(risks>0);
            breakdowns.gameObject.SetActive(failures>0);
            if(risks>0){
                threats.rectTransform.anchoredPosition=new Vector2(0,y-28);
                threats.text=(text.Russian?"Под угрозой · ":"At risk · ")+risks;
            }
            if(failures>0){
                breakdowns.rectTransform.anchoredPosition=new Vector2(0,-y);
                breakdowns.text=text.Format("repair.alert",failures)+(clock<0?"":$" · {clock/60:00}:{clock%60:00}");
            }
        }

        internal static (int group,float priority,int index) Priority(CityUpkeep city,int i)
        {
            if(i>=city.Open) return (5,0,i);
            if(Working(city,i)) return (4,0,i);
            var d=city.State.districts[i];
            if(d.broken) return d.ruined ? (1,0,i) : (0,city.CollapseIn(i),i);
            return (AtRisk(city,i) ? 2 : 3,-d.anger,i);
        }

        void Show(bool report)
        {
            if (!report) model.Tutorial.Complete(Lessons.Residents);
            var card = menus.Districts(text[report ? "civic.away" : "civic.title"],!report,Glyph.Trees,spacious:true);
            var p = city.Plan;
            var summary=ui.Icon(card,Glyph.Navy,0,196,788,64).rectTransform;
            ui.Icon(summary,Glyph.MintLine,0,34,196,5);
            void Stat(int x,Glyph icon,string value){
                ui.Icon(summary,icon,x-79,-3,44,44);
                ui.Label(summary,value,x+22,-3,156,46,27);
            }
            if(report){
                string elapsed=city.AwaySeconds<60 ? city.AwaySeconds+(text.Russian?" сек":" sec") :
                    (city.AwaySeconds/60)+(text.Russian?" мин":" min");
                Stat(-258,Glyph.Clock,elapsed);
                Stat(0,Glyph.Recycle,(text.Russian?"Убрано ":"Cleaned ")+city.Collected);
                Stat(258,Glyph.Coins,"+"+text.Format("cash",city.Earnings));
            }
            else {
                ui.Label(summary,text.Format("civic.help",p.critical),-101,-3,558,46,21);
                var wallet=ui.Icon(summary,Glyph.Ice,292,-2,184,48).rectTransform;
                ui.Icon(wallet,Glyph.Coin,-67,0,37,37);
                ui.Label(wallet,text.Format("cash",model.Cash),20,1,133,42,25).color=HudFactory.Ink;
            }
            for(int i=0;i<order.Length;i++) order[i]=i;
            if(!report) System.Array.Sort(order,(a,b)=>Priority(city,a).CompareTo(Priority(city,b)));
            for(int slot=0;slot<order.Length;slot++)
            {
                int i=order[slot];
                int area=i;
                var d=city.State.districts[i];
                var row=ui.Icon(card,Glyph.Paper,0,111-slot*80,820,78).rectTransform;
                ui.Icon(row,(Glyph)((int)Glyph.Block+i),-353,3,91,76);
                var name=ui.Label(row,text["civic.area"+i],-221,0,166,62,22);
                name.alignment=TextAnchor.MiddleLeft;
                if(i==last.area && !report) name.color=calm;
                if(i>=city.Open){
                    ui.Label(row,text["civic.lock"],116,0,470,42,19).color=Color.gray;
                    continue;
                }
                var percent=ui.Icon(row,Glyph.Navy,-94,0,81,45);
                ui.Label(percent.transform,Percent(Mathf.FloorToInt(d.anger),city.Trend(i)),0,1,78,41,21);
                bool danger=AtRisk(city,i);
                bool primary=report || (slot==0 && (d.broken || danger) && !Working(city,i));
                Glyph emphasis=primary ? Glyph.Blue : Glyph.Ice;
                var detail=danger ? ui.Button(row,HudFactory.Center,73,0,233,66,()=>{menus.Close();menus.Risk(area);},Glyph.Paper)
                    : ui.Rect(row,"Condition",HudFactory.Center,73,0,233,66);
                if(danger) detail.GetComponent<Image>().color=Color.clear;
                ui.Icon(detail,d.broken?Glyph.Wrench:danger?Glyph.Warning:Glyph.Recycle,-92,0,36,36);
                string info=d.broken?text[city.Damage(i)]:danger?text.Format("risk.target",text["risk.name"+city.RiskTarget(i)]):
                    text.Format("civic.trash",d.Count,p.litterSlots);
                if(!d.broken && !danger && city.Bonus(i)) info+="\n"+text.Format("civic.bonus",p.amenityReduction);
                var condition=ui.Label(detail,info,d.broken?-9:23,d.broken?15:0,d.broken?125:185,d.broken?33:64,21);
                condition.alignment=TextAnchor.MiddleLeft;
                if(d.broken){
                    var clock=ui.Icon(detail,Glyph.Coral,-13,-15,117,29);
                    int left=city.CollapseIn(i);
                    if(!d.ruined) ui.Icon(clock.transform,Glyph.Alarm,-39,1,22,22);
                    ui.Label(clock.transform,d.ruined?text["decay.ruins"]:$"{left/60}:{left%60:00}",d.ruined?0:10,1,90,27,19);
                }
                if (d.broken)
                {
                    var guide = ui.Button(row,HudFactory.Center,187,0,126,50,() =>
                    {
                        menus.Close();
                        if (city.Target==area) city.Select(-1);
                        else menus.Repair(area);
                    },!report && city.Target==i ? Glyph.Ice : emphasis);
                    ui.Label(guide,text[city.Target == i ? "civic.cancel" : "repair.free"],0,0,120,44,18);
                }
                else
                {
                    if (d.litter == 0) continue;
                    var path = ui.Button(row,HudFactory.Center,296,0,188,50,()=>menus.TrackLitter(area),!report && city.CleanupArea==area ? Glyph.Ice : emphasis);
                    ui.Label(path,text[city.CleanupArea==area ? "civic.cancel" : "yard.path"],0,0,168,43,20);
                    continue;
                }
                int cost = city.RepairCost(i);
                var action = ui.Button(row,HudFactory.Center,327,0,144,50,() =>
                {
                    if (!city.Service(area)) return;
                    menus.Close();
                    Show(false);
                },report ? Glyph.Blue : Glyph.Ice);
                action.GetComponent<Button>().interactable = model.Cash >= cost;
                ui.Label(action,text.Format("civic.pay",cost),0,0,138,46,18);
            }
            ui.Label(card,text.Format("decay.tip",p.repairSeconds,p.rebuildSeconds),0,-272,778,47,17);
        }
    }
}
