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
        readonly Text caption;
        readonly Camera camera;
        readonly Text[] markers = new Text[ResidentState.Areas];
        readonly Text[] instructions = new Text[ResidentState.Areas];
        readonly Image[] zones = new Image[ResidentState.Areas];
        readonly HudProgressBar[] progress = new HudProgressBar[ResidentState.Areas];
        readonly RepairRing ring;
        readonly DistrictAlerts alerts;
        public bool AlertVisible=>alerts.Visible;
        public void Dispose()=>alerts.Dispose();
        readonly int[] countdown=new int[ResidentState.Areas];
        readonly string[] damage = new string[ResidentState.Areas];
        readonly Color alert = HudFactory.Brick;
        readonly Color concern = HudFactory.Ochre;
        readonly Color calm = HudFactory.Pine;
        (int area, int level, int work, string locale, int failures,int trend) last;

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
                var badge=ui.Button(play,HudFactory.Center,0,0,232,74,()=>menus.Repair(index),Glyph.Plate);
                markers[i] = ui.Label(badge,"",0,15,218,27,18);
                progress[i]=new HudProgressBar(ui,badge,0,-14,202);
                progress[i].Track.gameObject.SetActive(false);
                instructions[i]=ui.Label(badge,"",0,-14,198,25,16);
                markers[i].color = alert;
                badge.gameObject.SetActive(false);
            }
            ring=ui.Rect(play,"Repair progress",HudFactory.Center,0,0,116,80).gameObject.AddComponent<RepairRing>();
            ring.raycastTarget=false;
            ring.gameObject.SetActive(false);
            button = ui.Button(play,Vector2.one,-116,-155,213,40,()=>Show(false),Glyph.Navy);
            button.GetComponent<Image>().color=HudFactory.Glass;
            caption = ui.Label(button,"",0,0,200,36,19);

            button.gameObject.SetActive(false);
            alerts=new DistrictAlerts(ui,play,text,city,menus,model);
        }

        internal static string Percent(int level,int trend)
        {
            if(level<0) return "—";
            return level+"%"+(trend<0 ? "<color=#75FF92>↓</color>" :
                trend>0 ? "<color=#FF655B>↑</color>" : "");
        }


        public void Track(Rect player, Rect bounds, float top, Vector2 feet)
        {
            bool repairing=city.Work>0 && city.Target>=0;
            if (ring.gameObject.activeSelf!=repairing) ring.gameObject.SetActive(repairing);
            if (repairing)
            {
                ring.rectTransform.anchoredPosition=feet;
                ring.SetProgress(city.RepairProgress);
            }
            for (int i = 0; i < markers.Length; i++)
            {
                var badge = (RectTransform)markers[i].transform.parent;
                if (!badge.gameObject.activeSelf) continue;
                var site=city.Site(i);
                var center=camera.WorldToScreenPoint(site);
                var zone=zones[i].rectTransform;
                zone.position=center;
                float diameter=2*city.Plan.repairRadius/zones[i].canvas.scaleFactor;
                zone.sizeDelta=diameter*new Vector2((camera.WorldToScreenPoint(site+camera.transform.right)-center).magnitude,
                    Mathf.Abs(camera.WorldToScreenPoint(site+Vector3.forward).y-center.y));
                if (repairing && city.Target==i)
                {
                    var half=badge.rect.size*.5f;
                    float gap=Mathf.Max(65,player.width*.5f+8);
                    float side=feet.x+gap+badge.rect.width<bounds.xMax ? 1 : -1;
                    badge.anchoredPosition=new Vector2(feet.x+side*(gap+half.x),
                        Mathf.Clamp(feet.y+half.y,bounds.yMin+half.y,top-half.y));
                    continue;
                }
                badge.position = camera.WorldToScreenPoint(site + Vector3.up * city.Plan.markerHeight);
                var at=badge.anchoredPosition;
                var extent=badge.rect.size*.5f;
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
            alerts.Tick();
            int work = city.Work > 0 ? Mathf.CeilToInt(city.Duration(city.Target) - city.Work) : 0;
            int failures=0;
            for (int i=0;i<markers.Length;i++)
            {
                var d=city.State.districts[i];
                bool broken=i<open && d.broken;
                var badge = markers[i].transform.parent;
                if (badge.gameObject.activeSelf != broken)
                {
                    badge.gameObject.SetActive(broken);
                    zones[i].gameObject.SetActive(broken);
                }
                if (!broken)
                {
                    damage[i]=null;
                    continue;
                }
                bool working=city.Target==i && work>0;
                failures++;
                if (working) progress[i].Set(city.RepairProgress);
                zones[i].color=working ? new Color(0,1,.4f,.13f) : new Color(1,.48f,.03f,.42f);
                string keyDamage=d.ruined?"decay.ruins":city.Damage(i);
                int left=city.CollapseIn(i);
                if (left!=countdown[i] || last.locale!=text["civic.title"] || damage[i]!=keyDamage || last.work!=work || progress[i].Track.gameObject.activeSelf!=working)
                {
                    progress[i].Track.gameObject.SetActive(working);
                    countdown[i]=left;
                    damage[i]=keyDamage;
                    markers[i].text=working ? text["nav.repair"] : text[keyDamage];
                    markers[i].color=working ? HudFactory.Ink : alert;
                    instructions[i].text=working ? text.Format("repair.stay",work) :
                        d.ruined ? text.Format("decay.work",Mathf.CeilToInt(city.Duration(i)-d.rebuildWork)) :
                        text.Format("decay.clock",left/60,left%60);
                    instructions[i].color=working ? HudFactory.Ink : concern;
                }
            }
            int local=area<0 || area>=open ? -1 : Mathf.FloorToInt(city.State.districts[area].anger);
            int direction=area<0?0:city.Trend(area);
            var key = (area, local, work, text["civic.title"], failures,direction);
            if (last == key) return;
            last = key;
            caption.color = failures>0 ? new Color32(255,191,125,255) : Color.white;
            caption.text = work > 0 ? text.Format("civic.work",work) :
                failures>0 ? text.Format("repair.alert",failures) : area<0 ? text["civic.title"] :
                text["civic.area"+area] + " · " + Percent(local,direction);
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
            else ui.Label(summary,text.Format("civic.help",p.critical,model.Cash),0,-3,776,46,21);
            for (int i = 0; i < ResidentState.Areas; i++)
            {
                int area=i;
                var d=city.State.districts[i];
                var row=ui.Icon(card,Glyph.Paper,0,111-i*80,820,78).rectTransform;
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
                bool danger=!d.broken && d.anger>=p.warning;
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
                    });
                    ui.Label(guide,text[city.Target == i ? "civic.cancel" : "repair.free"],0,0,120,44,18);
                }
                else
                {
                    if (d.litter == 0) continue;
                    var path = ui.Button(row,HudFactory.Center,296,0,188,50,()=>menus.TrackLitter(area));
                    ui.Label(path,text[city.CleanupArea==area ? "civic.cancel" : "yard.path"],0,0,168,43,20);
                    continue;
                }
                int cost = city.RepairCost(i);
                var action = ui.Button(row,HudFactory.Center,327,0,144,50,() =>
                {
                    if (!city.Service(area)) return;
                    menus.Close();
                    Show(false);
                });
                action.GetComponent<Button>().interactable = model.Cash >= cost;
                ui.Label(action,text.Format("civic.pay",cost),0,0,138,46,18);
            }
            ui.Label(card,text.Format("decay.tip",p.repairSeconds,p.rebuildSeconds),0,-272,778,47,17);
        }
    }
}
