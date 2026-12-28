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
        readonly Color alert = new Color32(255,117,87,255);
        readonly Color concern = new Color32(255,212,75,255);
        readonly Color calm = new Color32(122,244,187,255);
        readonly Text[] levels = new Text[ResidentState.Areas];
        readonly (int level, bool broken, bool selected,int trend)[] previous = new (int, bool, bool,int)[ResidentState.Areas];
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
            button = ui.Button(play, Vector2.one,-142,-132,262,76,()=>Show(false),Glyph.Plate);
            caption = ui.Label(button,"",0,14,248,31,20);
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i] = ui.Label(button,"",49*i-98,-14,52,26,15);
                previous[i] = (-2,false,false,0);
            }
            button.gameObject.SetActive(false);
            alerts=new DistrictAlerts(ui,play,text,city,menus,model);
        }

        internal static string Percent(int level,int trend)
        {
            if(level<0) return "—";
            return level+"%"+(trend<0 ? "<color=#75FF92>↓</color>" :
                trend>0 ? "<color=#FF655B>↑</color>" : "");
        }

        Color Tint(float anger) => anger >= city.Plan.warning ? alert :
            anger >= city.Plan.complaints ? concern : calm;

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
            for (int i = 0; i < levels.Length; i++)
            {
                var d = city.State.districts[i];
                int level = i < open ? Mathf.FloorToInt(d.anger) : -1;
                bool broken = i < open && d.broken;
                bool selected = i == area;
                int trend=city.Trend(i);
                if (previous[i] != (level, broken, selected,trend))
                {
                    previous[i] = (level, broken, selected,trend);
                    var label = levels[i];
                    label.color = level < 0 ? Color.gray : broken ? alert : Tint(level);
                    label.text = (broken ? "!" : "") + Percent(level,trend);
                    label.fontSize = label.resizeTextMaxSize = selected ? 17 : 14;
                }
                bool danger=trend>0 && !broken && d.anger>=city.Plan.warning;
                levels[i].transform.localScale=Vector3.one*(danger ? 1.09f+.09f*Mathf.Sin(Time.time*2*Mathf.PI/city.Plan.pulseSeconds) : 1);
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
                    markers[i].color=working ? Color.white : alert;
                    instructions[i].text=working ? text.Format("repair.stay",work) :
                        d.ruined ? text.Format("decay.work",Mathf.CeilToInt(city.Duration(i)-d.rebuildWork)) :
                        text.Format("decay.clock",left/60,left%60);
                    instructions[i].color=working ? Color.white : concern;
                }
            }
            int local = area<0 ? -1 : previous[area].level;
            int direction=area<0?0:previous[area].trend;
            var key = (area, local, work, text["civic.title"], failures,direction);
            if (last == key) return;
            last = key;
            caption.color = work > 0 ? concern : failures>0 ? alert : local < 0 ? Color.gray : Tint(local);
            caption.text = work > 0 ? text.Format("civic.work",work) :
                failures>0 ? text.Format("repair.alert",failures) : area<0 ? text["civic.title"] :
                text["civic.area"+area] + " · " + Percent(local,direction);
        }

        void Show(bool report)
        {
            if (!report) model.Tutorial.Complete(Lessons.Residents);
            var card = menus.Districts(text[report ? "civic.away" : "civic.title"]);
            var p = city.Plan;
            string intro = report ? text.Format("civic.summary",city.AwaySeconds/60,city.Collected,city.Earnings) :
                text.Format("civic.help",p.critical,model.Cash);
            ui.Label(card,intro,0,137,760,36,21).color = concern;
            for (int i = 0; i < ResidentState.Areas; i++)
            {
                int area = i;
                int y = 90 - i*55;
                var d = city.State.districts[i];
                var row = ui.Icon(card,Glyph.Plate,0,y,772,55).transform;
                var name = ui.Label(row,text["civic.area"+i],-284,0,180,46,21);
                if (i == last.area && !report) name.color = concern;
                if (i >= city.Open)
                {
                    ui.Label(row,text["civic.lock"],60,0,470,42,19).color = Color.gray;
                    continue;
                }
                var status = ui.Label(row,Percent(Mathf.FloorToInt(d.anger),city.Trend(i)),-147,0,80,40,23);
                status.color = Tint(d.anger);
                string info = d.broken ? text[city.Damage(i)] :
                    text.Format("civic.trash",d.Count,p.litterSlots);
                if (d.ruined) info+="\n"+text["decay.ruins"];
                else if (d.broken) info+="\n"+text.Format("decay.clock",city.CollapseIn(i)/60,city.CollapseIn(i)%60);
                else if (d.anger>=p.warning) info=text.Format("risk.target",text["risk.name"+city.RiskTarget(i)])+"\n"+text["risk.more"];
                else if (city.Bonus(i)) info+="\n"+text.Format("civic.bonus",p.amenityReduction);
                bool danger=!d.broken && d.anger>=p.warning;
                if(danger){
                    var detail=ui.Button(row,HudFactory.Center,-10,0,190,50,()=>{menus.Close();menus.Risk(area);});
                    ui.Label(detail,info,0,0,184,48,17).color=concern;
                }
                else ui.Label(row,info,-10,0,190,54,19).color = d.broken ? alert : Color.white;
                if (d.broken)
                {
                    var guide = ui.Button(row,HudFactory.Center,142,0,108,50,() =>
                    {
                        menus.Close();
                        if (city.Target==area) city.Select(-1);
                        else menus.Repair(area);
                    });
                    ui.Label(guide,text[city.Target == i ? "civic.cancel" : "repair.free"],0,0,99,40,17);
                }
                else
                {
                    if (d.litter == 0) continue;
                    var path = ui.Button(row,HudFactory.Center,285,0,166,50,()=>menus.TrackLitter(area));
                    ui.Label(path,text[city.CleanupArea==area ? "civic.cancel" : "yard.path"],0,0,154,42,17);
                    continue;
                }
                int cost = city.RepairCost(i);
                var action = ui.Button(row,HudFactory.Center,285,0,166,50,() =>
                {
                    if (!city.Service(area)) return;
                    menus.Close();
                    Show(false);
                });
                action.GetComponent<Button>().interactable = model.Cash >= cost;
                ui.Label(action,text.Format("civic.pay",cost),0,0,154,42,18);
            }
            ui.Label(card,text.Format("decay.tip",p.repairSeconds,p.rebuildSeconds),0,-191,750,52,19);
        }
    }
}
