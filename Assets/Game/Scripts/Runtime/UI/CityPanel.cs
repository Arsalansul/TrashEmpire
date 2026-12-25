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
        readonly Color alert = new Color32(255,117,87,255);
        readonly Color concern = new Color32(255,212,75,255);
        readonly Color calm = new Color32(122,244,187,255);
        readonly Text[] levels = new Text[ResidentState.Areas];
        readonly (int level, bool broken, bool selected)[] previous = new (int, bool, bool)[ResidentState.Areas];
        (int area, int level, int work, string locale) last;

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
                var badge = ui.Icon(play,Glyph.Plate,0,0,164,38);
                markers[i] = ui.Label(badge.transform,"",0,0,154,32,16);
                markers[i].color = alert;
                badge.gameObject.SetActive(false);
            }
            button = ui.Button(play, Vector2.one,-142,-132,262,76,()=>Show(false),Glyph.Plate);
            caption = ui.Label(button,"",0,14,202,31,20);
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i] = ui.Label(button,"",49*i-98,-14,52,26,15);
                previous[i] = (-2,false,false);
            }
            button.gameObject.SetActive(false);
        }

        Color Tint(float anger) => anger >= city.Plan.warning ? alert :
            anger >= city.Plan.complaints ? concern : calm;

        public void Track(Rect player, Rect bounds, float top)
        {
            for (int i = 0; i < markers.Length; i++)
            {
                var badge = (RectTransform)markers[i].transform.parent;
                if (!badge.gameObject.activeSelf) continue;
                badge.position = camera.WorldToScreenPoint(city.Site(i) + Vector3.up * city.Plan.markerHeight);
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
            }
            for (int i = 0; i < levels.Length; i++)
            {
                var d = city.State.districts[i];
                int level = i < open ? Mathf.FloorToInt(d.anger) : -1;
                bool broken = i < open && d.broken;
                bool selected = i == area;
                if (previous[i] != (level, broken, selected))
                {
                    previous[i] = (level, broken, selected);
                    var label = levels[i];
                    label.color = level < 0 ? Color.gray : broken ? alert : Tint(level);
                    label.text = level < 0 ? "—" : (broken ? "!" : "") + level + "%";
                    label.fontSize = label.resizeTextMaxSize = selected ? 17 : 14;
                }
                var badge = markers[i].transform.parent;
                if (badge.gameObject.activeSelf != broken) badge.gameObject.SetActive(broken);
                if (!broken)
                {
                    if (markers[i].text.Length>0) markers[i].text=string.Empty;
                    continue;
                }
                if (last.locale != text["civic.title"] || markers[i].text.Length == 0)
                    markers[i].text=text[city.Damage(i)];
            }
            int work = city.Work > 0 ? Mathf.CeilToInt(city.Plan.repairSeconds - city.Work) : 0;
            int local = area<0 ? -1 : previous[area].level;
            var key = (area, local, work, text["civic.title"]);
            if (last == key) return;
            last = key;
            caption.color = work > 0 ? concern : local < 0 ? Color.gray : Tint(local);
            caption.text = area<0 ? text["civic.title"] : work > 0 ? text.Format("civic.work",work) :
                text["civic.area"+area] + " · " + (local < 0 ? "—" : local + "%");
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
                var status = ui.Label(row,Mathf.FloorToInt(d.anger)+"%",-147,0,80,40,23);
                status.color = Tint(d.anger);
                string info = d.broken ? text[city.Damage(i)] :
                    text.Format("civic.trash",d.Count,p.litterSlots);
                if (city.Bonus(i)) info+="\n"+text.Format("civic.bonus",p.amenityReduction);
                ui.Label(row,info,-10,0,190,54,19).color = d.broken ? alert : Color.white;
                if (d.broken)
                {
                    var guide = ui.Button(row,HudFactory.Center,142,0,108,50,() =>
                    {
                        city.Select(city.Target == area ? -1 : area);
                        menus.Close();
                    });
                    ui.Label(guide,text[city.Target == i ? "civic.cancel" : "civic.walk"],0,0,99,40,17);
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
            ui.Label(card,text.Format("civic.tip",p.repairSeconds),0,-191,750,52,19);
        }
    }
}
