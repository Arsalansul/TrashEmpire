using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed partial class HudMenus
    {
        readonly CityNavigation navigation;
        internal readonly UpgradeCatalog Offers;
        readonly HudFactory ui;
        readonly GameText text;
        readonly ProjectOpening opening;
        readonly ProjectView projects;
        readonly CityUpkeep upkeep;
        readonly DeliverySession delivery;
        readonly FactorySession factory;
        readonly Playground yard;
        readonly SalvageSession salvage;
        readonly RectTransform root, play, joystick;
        readonly Camera camera;
        readonly ShiftModel model;
        RectTransform overlay;
        readonly Text[] waits=new Text[DistrictRequests.Areas];
        bool showingRequests;
        Vector3 position;
        Quaternion rotation;
        float zoom;
        public bool IsOpen => overlay && overlay.gameObject.activeSelf;

        public HudMenus(StoreService store,CityNavigation navigation, HudFactory ui, RectTransform root, RectTransform play, Camera camera, ShiftModel model, RectTransform joystick, GameText text, Playground yard, FactorySession factory, DeliverySession delivery, CityUpkeep upkeep, ProjectView projects, ProjectOpening opening, SalvageSession salvage)
        {
            this.store=store;
            this.salvage=salvage;
            Offers = new UpgradeCatalog(model,yard,factory);
            this.navigation = navigation;
            this.opening = opening;
            this.projects = projects;
            this.upkeep = upkeep;
            this.delivery = delivery;
            this.factory = factory;
            this.yard = yard;
            this.text = text;
            this.ui = ui;
            this.root = root;
            this.play = play;
            this.camera = camera;
            this.model = model;
            this.joystick = joystick;
        }

        System.Action refreshCatalog;
        public void RefreshCatalog()
        {
            if(refreshCatalog==null || store.payments.LoadingCatalog) return;
            var redraw=refreshCatalog;
            Close();
            redraw();
        }

        public void Close()
        {
            if (!IsOpen) return;
            refreshCatalog=null;
            rewardClock=null;
            showingRequests=false;
            if (projects.Preview>=0) projects.Show(-1);
            if (camera) camera.transform.SetPositionAndRotation(position, rotation);
            if (camera) camera.orthographicSize = zoom;
            overlay.gameObject.SetActive(false);
            Object.Destroy(overlay.gameObject);
            play.gameObject.SetActive(true);
            if (volumeEdited)
            {
                volumeEdited = false;
                model.CommitVolume();
            }
        }

        RectTransform menuShade;

        internal void FitMenuShade()
        {
            if (!menuShade) return;
            // The panel stays inside the safe area. Only the shade reaches the canvas edges.
            var size = ((RectTransform)root.parent).rect.size;
            menuShade.offsetMin = -Vector2.Scale(root.anchorMin, size);
            menuShade.offsetMax = Vector2.Scale(Vector2.one - root.anchorMax, size);
        }

        void SetShade(Color color)
        {
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = Color.clear;
            menuShade = new GameObject("Menu shade", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            menuShade.SetParent(overlay, false);
            menuShade.anchorMin = Vector2.zero;
            menuShade.anchorMax = Vector2.one;
            menuShade.GetComponent<Image>().color = color;
            FitMenuShade();
        }

        void Open()
        {
            position = camera.transform.position;
            rotation = camera.transform.rotation;
            zoom = camera.orthographicSize;
            play.gameObject.SetActive(false);
            overlay = ui.Rect(root, UiId.HudMenus_Open_Overlay);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
        }

        internal RectTransform Districts(string title,bool work=true,Glyph icon=Glyph.Gift,bool spacious=false)
        {
            Open();
            SetShade(new Color(.02f, .05f, .17f, .65f));
            float height=spacious?610:486;
            float y=height/2-39;
            var card = ui.Icon(overlay, UiId.HudMenus_Districts_Card, height: height).rectTransform;
            if(spacious){
                var header=(RectTransform)card.Find("Header");
                header.sizeDelta=new Vector2(header.sizeDelta.x,158);
                header.anchoredPosition=Vector2.up*232;
                card.Find("Accent").gameObject.SetActive(false);
            }
            if(!spacious) ui.Icon(card, UiId.HudMenus_Districts_Icon, glyph: work?Glyph.Helmet:icon, y: y);
            ui.Label(card, UiId.HudMenus_Districts_Label, title, y: y+3).color=Color.white;
            CloseButton(card,39);
            return card;
        }

        RectTransform Window(string title, Glyph icon, bool closable=true)
        {
            Open();
            SetShade(new Color(.02f, .05f, .17f, .58f));
            var card = ui.Icon(overlay, UiId.HudMenus_Window_Card).rectTransform;
            ui.Icon(card, UiId.HudMenus_Window_Icon, glyph: icon);
            ui.Label(card, UiId.HudMenus_Window_Label, title).color=Color.white;
            if(closable) CloseButton(card,42);
            return card;
        }

        void CloseButton(RectTransform panel,float offset=50)
        {
            var close = ui.Button(panel, UiId.HudMenus_CloseButton_Close, Close, y: -offset);
            ui.Icon(close, UiId.HudMenus_CloseButton_Close2);
        }

        public void PickupFilters()
        {
            var card = Window(text["pickup.title"],Glyph.Pack);
            var options = new[] { PickupBlock.Paused, PickupBlock.Plastic, PickupBlock.Cardboard, PickupBlock.Glass, PickupBlock.Products };
            var keys = new[] { "pickup.auto", "pickup.plastic", "pickup.box", "pickup.glass", "pickup.products" };
            var states = new Text[options.Length];
            void Draw()
            {
                for (int i = 0; i < options.Length; i++)
                {
                    bool on = i == 0 ? model.AutoPickup : (model.Blocked & options[i]) == 0;
                    states[i].text = text[on ? "pickup.on" : "pickup.off"];
                    states[i].color = on ? Mint : HudFactory.Brick;
                }
            }
            for (int i = 0; i < options.Length; i++)
            {
                var option = options[i];
                var row = ui.Button(card, UiId.HudMenus_PickupFilters_Row, () =>
                {
                    model.TogglePickup(option);
                    Draw();
                }, glyph: i == 0 ? Glyph.Work : Glyph.Plate, sound: Sound.Toggle, y: 48-i*49);
                ui.Label(row, UiId.HudMenus_PickupFilters_Label, text[keys[i]]);
                states[i] = ui.Label(row, UiId.HudMenus_PickupFilters_States, "");
            }
            Draw();
        }

        public void Map()
        {
            Open();
            var map = new NavigationMap(ui,text,navigation,upkeep,camera,overlay,Close,Repair);
            map.Draw(delivery.State.completed>0 ? () => { Close(); Projects(); } : null,EastRequirements,()=>{ Close(); Requests(); });
        }

        public void Requests()
        {
            long now=upkeep.Now;
            upkeep.RefreshRequests(now);
            var card=Districts(text["jobs.title"]);
            showingRequests=true;
            var back=ui.Button(card, UiId.HudMenus_Requests_Back, ()=>{Close();Map();});
            ui.Label(back, UiId.HudMenus_Requests_Navtitle, text["nav.title"]);
            ui.Label(card, UiId.HudMenus_Requests_Jobshelp, text["jobs.help"]).color=Gold;
            for(int i=0;i<DistrictRequests.Areas;i++){
                int area=i;
                waits[i]=null;
                var row=ui.Icon(card, UiId.HudMenus_Requests_Row, y: 87-i*48).rectTransform;
                var job=upkeep.Requests.slots[i];
                bool video=job?.Ready==true && OffersDouble(ClaimVideo.Request);
                ui.Label(row, UiId.HudMenus_Requests_Civicarea, text[i<5?"civic.area"+i:i==5?"scrap.yard":"scrap.airport"], x: video?-309:-295, width: video?165:194);
                if(job==null || job.goal==0){
                    if(job!=null && job.next>now)
                        waits[i]=ui.Label(row, UiId.HudMenus_Requests_Waits, "");
                    else ui.Label(row, UiId.HudMenus_Requests_Jobslock, text["jobs.lock"+i]).color=Color.gray;
                    continue;
                }
                ui.Label(row, UiId.HudMenus_Requests_Label, text["jobs."+job.kind], x: video?-107:-43, width: video?228:298);
                ui.Label(row, UiId.HudMenus_Requests_Label2, job.progress+"/"+job.goal, x: video?50:162, width: video?80:107).color=job.Ready ? Mint : HudFactory.Ink;
                if(!job.Ready){
                    ui.Label(row, UiId.HudMenus_Requests_Label3, text.Format("cash",job.reward)).color=Gold;
                    continue;
                }
                RewardButtons(row,ClaimVideo.Request,job.reward,
                    ()=>yard.State.ClaimRequest(area,model,upkeep.Now),Requests,video?242:302,0,video?296:176,46);
            }
            UpdateRequests(now,false);
        }

        public void UpdateRequests(long now,bool changed)
        {
            if(rewardClock) UpdateRewardClock(now);
            if(!showingRequests) return;
            if(changed){ Close(); Requests(); return; }
            for(int i=0;i<waits.Length;i++){
                if(!waits[i]) continue;
                long left=System.Math.Max(0,upkeep.Requests.slots[i].next-now);
                waits[i].text=text.Format("jobs.wait",left/60,(left%60).ToString("00"));
            }
        }

        public void Risk(int area)
        {
            if(IsOpen || upkeep.State.districts[area].broken) return;
            var p=upkeep.Plan;
            int target=upkeep.RiskTarget(area);
            var card=Districts(text["decay.danger"]);
            ui.Label(card, UiId.HudMenus_Risk_Civicarea, text["civic.area"+area]+" · "+text["risk.name"+target]).color=Gold;
            ui.Label(card, UiId.HudMenus_Risk_Riskbefore, text.Format("risk.before",p.critical,DistrictAlerts.Loss(text,target,p)));
            ui.Label(card, UiId.HudMenus_Risk_Riskfuture, text.Format("risk.future",upkeep.RepairCost(area),p.collapseSeconds/60f,upkeep.RebuildCost(area))).color=Gold;
            ui.Label(card, UiId.HudMenus_Risk_Riskclean, text["risk.clean"]).color=Mint;
            bool guide=!delivery.Driving && upkeep.State.districts[area].Count>0;
            var go=ui.Button(card, UiId.HudMenus_Risk_Go, ()=>{
                if(guide){
                    navigation.Choose(null);
                    upkeep.Select(-1);
                    upkeep.TrackLitter(area);
                }
                Close();
            });
            ui.Label(go, UiId.HudMenus_Risk_Yardpath, text[guide?"yard.path":"resume"]);
        }

        public void Repair(int area)=>Repair(area,false);
        public void Repair(int area,bool lesson)
        {
            if (IsOpen || !upkeep.State.districts[area].broken) return;
            var district=upkeep.State.districts[area];
            var card=Districts(text[lesson?"risk.lesson":district.ruined?"decay.rebuild":"nav.repair"]);
            int id=upkeep.RiskTarget(area);
            var p=upkeep.Plan;
            int seconds=upkeep.CollapseIn(area);
            string site=district.AmenityDown ? upkeep.RepairHint(area) : "repair.site"+area;
            string damage=district.ruined?text.Format("risk.lost",text["risk.name"+id]):text[upkeep.Damage(area)];
            ui.Label(card, UiId.HudMenus_Repair_Civicarea, text["civic.area"+area]+" · "+damage).color=Gold;
            ui.Label(card, UiId.HudMenus_Repair_RisklessonWhy, lesson?text.Format("risk.lessonWhy",p.critical):text[site]);
            ui.Label(card, UiId.HudMenus_Repair_Label, DistrictAlerts.Loss(text,id,p)).color=Gold;
            string details=district.ruined ? text.Format("decay.help",Mathf.CeilToInt(upkeep.Duration(area)-district.rebuildWork)) :
                text.Format("risk.deadline",seconds/60,seconds%60,upkeep.RebuildCost(area),p.repairSeconds,p.rebuildSeconds);
            ui.Label(card, UiId.HudMenus_Repair_Label2, details).color=Mint;
            ui.Label(card, UiId.HudMenus_Repair_Riskkeep, lesson?text[site]:text["risk.keep"]);
            var walk=ui.Button(card, UiId.HudMenus_Repair_Walk, () =>
            {
                if (!delivery.Driving && upkeep.Target!=area)
                {
                    navigation.Choose(null);
                    upkeep.Select(area);
                }
                Close();
            });
            ui.Label(walk, UiId.HudMenus_Repair_Yardpath, text[delivery.Driving || upkeep.Work>0 && upkeep.Target==area ? "resume" : "yard.path"]);
            int cost=upkeep.RepairCost(area);
            var pay=ui.Button(card, UiId.HudMenus_Repair_Pay, () =>
            {
                if (upkeep.Service(area)) Close();
            });
            pay.GetComponent<Button>().interactable=model.Cash>=cost;
            ui.Label(pay, UiId.HudMenus_Repair_Riskrestore, text.Format(district.ruined?"risk.restore":"repair.instant",cost));
        }

        public void Collection(int selected)
        {
            var card=Window(text["cars.title"],Glyph.Gear);
            for(int i=0;i<3;i++){
                int x=(i-1)*177;
                bool owned=salvage.Collected(i);
                var tile=ui.Icon(card, UiId.HudMenus_Collection_Tile, x: x).rectTransform;
                Color paint=i==0 ? new Color32(235,77,52,255) : i==1 ? new Color32(45,165,255,255) : new Color32(142,206,46,255);
                if(!owned && !salvage.Rare(i)) paint=Color.gray;
                void Shape(float px,float py,float w,float h,Color color){
                    var image=ui.Icon(tile, UiId.HudMenus_Collection_Image, x: px, y: py, width: w, height: h);
                    image.sprite=null;
                    image.color=color;
                }
                Shape(-5,29,i==1?70:54,22,paint);
                Shape(-5,28,i==1?61:46,14,new Color32(181,232,248,255));
                Shape(-9,28,5,16,paint);
                Shape(0,13,110,i==2?23:17,paint);
                Shape(49,14,10,7,Color.yellow);
                for(int side=-1;side<=1;side+=2){
                    ui.Icon(tile, UiId.HudMenus_Collection_Circle, x: side*34).color=Color.black;
                    ui.Icon(tile, UiId.HudMenus_Collection_Circle2, x: side*34).color=Color.white;
                }
                ui.Label(tile, UiId.HudMenus_Collection_Carsmodel, text["cars.model"+i]).color=owned?Mint:HudFactory.Ink;
                ui.Label(tile, UiId.HudMenus_Collection_Carsowned, text[owned?"cars.owned":salvage.Rare(i)?"cars.here":"cars.wait"]).color=owned?Mint:Gold;
            }
            if(selected<0){
                ui.Label(card, UiId.HudMenus_Collection_Carshelp, text["cars.help"]);
                return;
            }
            int cost=model.Config.salvage.restorationCost;
            ui.Label(card, UiId.HudMenus_Collection_Carsmodel2, text["cars.model"+selected]).color=Gold;
            var strip=ui.Button(card, UiId.HudMenus_Collection_Strip, ()=>{Close();salvage.Act();});
            ui.Label(strip, UiId.HudMenus_Collection_Carsstrip, text["cars.strip"]);
            var restore=ui.Button(card, UiId.HudMenus_Collection_Restore, ()=>{
                if(salvage.RestoreCar(selected)) Close();
            });
            restore.GetComponent<Button>().interactable=model.Cash>=cost;
            ui.Label(restore, UiId.HudMenus_Collection_Carsrestore, text.Format("cars.restore",cost));
        }

        public void EastRequirements(bool airport)
        {
            var p=model.Config.salvage;
            int done=airport ? yard.State.vehicles : delivery.State.completed;
            int required=airport ? p.requiredCars : p.trips;
            int price=airport ? p.flightsCost : p.admission;
            var card=Window(text[airport ? "scrap.airport" : "scrap.yard"],Glyph.Map);
            ui.Label(card, UiId.HudMenus_EastRequirements_Scrapcars, text.Format(airport ? "scrap.cars" : "scrap.trips",Mathf.Min(done,required),required)).color=done>=required ? Mint : Gold;
            int missing=Mathf.Max(0,price-model.Cash);
            if (salvage.CanUnlock(airport))
            {
                ui.Label(card, UiId.HudMenus_EastRequirements_Label, text.Format("cash",model.Cash));
                ui.Label(card, UiId.HudMenus_EastRequirements_Eastready, text["east.ready"]).color=Mint;
                ui.Label(card, UiId.HudMenus_EastRequirements_Eastsouth, text[airport ? "east.south" : "east.bridge"]);
                var unlock=ui.Button(card, UiId.HudMenus_EastRequirements_Unlock, () =>
                {
                    if (!salvage.TryUnlock(airport)) return;
                    Close();
                    navigation.GuideEast(airport);
                });
                ui.Label(unlock, UiId.HudMenus_EastRequirements_Scrapbuy, text.Format("scrap.buy",price));
                return;
            }
            ui.Label(card, UiId.HudMenus_EastRequirements_Scrapbuy2, text.Format("scrap.buy",price)).color=missing==0 ? Mint : Gold;
            bool needsYard=airport && !yard.State.salvageOpen;
            bool needsOrders=!airport && (done<required || missing>0);
            bool needsScrap=airport && (done<required || missing>0 || yard.State.scrapStep!=0);
            string help=needsYard ? "east.first" : !navigation.EastReachable ? "yard.finish" :
                !delivery.Available ? "east.factory" : airport ? "east.cars" : "east.trips";
            ui.Label(card, UiId.HudMenus_EastRequirements_Label2, text[help]);
            ui.Label(card, UiId.HudMenus_EastRequirements_Eastmissing, missing>0 ? text.Format("east.missing",missing) :
                text[airport ? "east.south" : "east.bridge"]).color=missing>0 ? Gold : Mint;
            string next=needsYard ? "scrap.yard" : !navigation.EastReachable || !delivery.Available ? "resume" :
                needsOrders ? "catalog.orders" : needsScrap ? "scrap.yard" : "east.gate";
            var button=ui.Button(card, UiId.HudMenus_EastRequirements_Button, () =>
            {
                Close();
                if(needsYard) EastRequirements(false);
                else if(navigation.EastReachable && delivery.Available)
                {
                    if(needsOrders) Order();
                    else navigation.GuideEast(airport && !needsScrap);
                }
            });
            ui.Label(button, UiId.HudMenus_EastRequirements_Label3, text[next]);
        }

        int ProjectPercent(int id)
        {
            var p=model.Config.projects;
            int percent=id==0 ? p.recoveryBonus : id==1 ? p.deliveryBonus : p.helperBonus;
            return percent+model.Bonus((Investment)((int)Investment.Fountain+id));
        }

        string ProjectEffect(int id){
            return text.Format("city.perk"+id,ProjectPercent(id));
        }

        public void Projects()
        {
            var card = Districts(text["city.projects"]);
            var p = model.Config.projects;
            var state = yard.State.projects;
            int trips = delivery.State.completed;
            ui.Label(card, UiId.HudMenus_Projects_Citybalance, text.Format("city.balance",model.Cash));
            ui.Label(card, UiId.HudMenus_Projects_Citypermanent, text["city.permanent"]).color=Mint;
            int completed=state.Completed(p);
            int left=state.Remaining(trips);
            bool active=state.Complete(p) && left>0;
            for(int i=0;i<ProjectProgress.Total;i++)
            {
                int id=i;
                var row=ui.Button(card, UiId.HudMenus_Projects_Row, ()=>{ Close(); Preview(id); }, y: active?68-i*80:78-i*66, height: active?79:65);
                ui.Icon(row, UiId.HudMenus_Projects_Icon, glyph: (Glyph)((int)Glyph.Fountain+i), width: active?76:63, height: active?76:63);
                ui.Label(row, UiId.HudMenus_Projects_Citysite, text["city.site"+i]).alignment=TextAnchor.MiddleLeft;
                var effect=ui.Label(row, UiId.HudMenus_Projects_Effect, ProjectEffect(i));
                effect.alignment=TextAnchor.MiddleLeft;
                bool done=state.Built(p,i);
                var badge=ui.Icon(row, UiId.HudMenus_Projects_Badge, glyph: done?Glyph.Stamp:Glyph.Work).rectTransform;
                if(done) badge.localRotation=Quaternion.Euler(0,0,4);
                ui.Label(badge, UiId.HudMenus_Projects_Citydone, done ? "✓ "+text["city.done"] :
                    text.Format("city.paid",state.Paid(i),p.Cost(i))).color=done?Mint:HudFactory.Ink;
            }
            bool paused=model.Residents.districts[3].AmenityDown;
            string info = paused ? text.Format("civic.paused",left) :
                !state.Complete(p) ? text.Format("city.goal",completed,ProjectProgress.Total) : left>0 ? text.Format("city.left",left) :
                text.Format("city.festival",p.festivalCost,p.festivalTrips);
            int eventY=active?-176:-127;
            ui.Icon(card, UiId.HudMenus_Projects_Stamp, y: eventY, height: active?88:80);
            ui.Icon(card, UiId.HudMenus_Projects_Party, y: eventY);
            ui.Label(card, UiId.HudMenus_Projects_Label, info, y: eventY+16);
            ui.Label(card, UiId.HudMenus_Projects_Citybenefit, text.Format("city.benefit",model.Config.residents.amenityReduction), y: eventY-17).color=paused ? Color.gray : Mint;
            if (!state.Complete(p))
                ui.Label(card, UiId.HudMenus_Projects_Cityterms, text.Format("city.terms",p.festivalCost,p.festivalTrips));
            if (!state.Complete(p) || left>0) return;
            for (int i=0;i<2;i++)
            {
                bool blue = i==1;
                var button = ui.Button(card, UiId.HudMenus_Projects_Button, () =>
                {
                    if (state.Celebrate(model,trips,blue)) { Close(); play.gameObject.SetActive(false); opening.Begin(3); }
                }, x: blue ? 181 : -181);
                button.GetComponent<Button>().interactable = model.Cash>=p.festivalCost;
                ui.Label(button, UiId.HudMenus_Projects_Cityblue, text[blue ? "city.blue" : "city.gold"]);
            }
        }

        void Preview(int id)
        {
            Open();
            projects.Show(id);
            var p = model.Config.projects;
            var state = yard.State.projects;
            camera.transform.rotation = Quaternion.Euler(42,0,0);
            camera.orthographicSize = p.previewSize;
            camera.transform.position = projects.Location(id)-camera.transform.right*p.previewSize*.61f
                +Vector3.up-camera.transform.forward*38;
            var card = ui.Icon(overlay, UiId.HudMenus_Preview_Card).rectTransform;
            ui.Label(card, UiId.HudMenus_Preview_Citysite, text["city.site"+id]).color=Color.white;
            ui.Label(card, UiId.HudMenus_Preview_Label, ProjectEffect(id)).color=Mint;
            ui.Label(card, UiId.HudMenus_Preview_Cityeffect, text.Format("city.effect"+id,p.rideMultiplier));
            var paid = ui.Label(card, UiId.HudMenus_Preview_Paid, "");
            var back = ui.Button(card, UiId.HudMenus_Preview_Back, ()=>{ Close(); Projects(); });
            ui.Label(back, UiId.HudMenus_Preview_Cityprojects, text["city.projects"]);
            for (int i=0;i<2;i++)
            {
                bool full = i==1;
                var pay = ui.Button(card, UiId.HudMenus_Preview_Pay, () =>
                {
                    if (!state.Fund(model,delivery.State.completed,id,full)) return;
                    Close();
                    if (state.Built(p,id)) { play.gameObject.SetActive(false); opening.Begin(id); }
                    else Preview(id);
                }, x: full ? 92 : -92);
                int due = p.Cost(id)-state.Paid(id);
                int amount = Mathf.Min(model.Cash,full ? due : Mathf.Min(due,p.installment));
                pay.gameObject.SetActive(due>0 && (!full || amount>p.installment));
                pay.GetComponent<Button>().interactable = amount>0;
                ui.Label(pay, UiId.HudMenus_Preview_Label2, text.Format("invest",amount));
            }
            paid.text = state.Built(p,id) ? text["city.done"] :
                text.Format("city.paid",state.Paid(id),p.Cost(id))+" · "+text.Format("cash",model.Cash);
        }

        bool volumeEdited;

        void VolumeRow(RectTransform card, string key, float y, float gain, System.Action<float> apply)
        {
            ui.Label(card, UiId.HudMenus_VolumeRow_Label, text[key], y: y);
            var percent = ui.Label(card, UiId.HudMenus_VolumeRow_Percent, "", y: y);
            var row = ui.Rect(card, UiId.HudMenus_VolumeRow_Row, name: key, y: y);
            row.GetComponent<Image>().color = Color.clear;
            ui.Rect(row, UiId.HudMenus_VolumeRow_Track).GetComponent<Image>().color =
                new Color32(10,20,51,255);
            var rail = ui.Rect(row, UiId.HudMenus_VolumeRow_Rail);
            var fill = ui.Rect(rail, UiId.HudMenus_VolumeRow_Fill);
            fill.GetComponent<Image>().color = new Color32(123,236,91,255);
            var handle = ui.Icon(rail, UiId.HudMenus_VolumeRow_Handle);
            var slider = row.GetComponent<Slider>();
            slider.targetGraphic = handle;
            slider.fillRect = fill;
            slider.handleRect = handle.rectTransform;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.value = gain * 100;
            percent.text = slider.value + "%";
            slider.onValueChanged.AddListener(value =>
            {
                percent.text = value + "%";
                apply(value / 100);
                volumeEdited = true;
            });
        }

        public void Settings()
        {
            var card = Window(text["settings"], Glyph.Gear);
            if(store?.payments?.LoadingCatalog==true) refreshCatalog=Settings;
            card.sizeDelta = new Vector2(580,560);
            foreach (RectTransform child in card)
                if (child.anchorMax == HudFactory.Center) child.anchoredPosition += Vector2.up*94;
            VolumeRow(card,"audio.music",133,model.MusicGain,v => model.SetVolume(v,model.EffectsGain));
            VolumeRow(card,"audio.effects",73,model.EffectsGain,v => model.SetVolume(model.MusicGain,v));
            Text label = null;
            var stick = ui.Button(card, UiId.HudMenus_Settings_Stick, ToggleStick, sound: Sound.Toggle);
            label = ui.Label(stick, UiId.HudMenus_Settings_Label, "");
            void UpdateLabel() => label.text = joystick.gameObject.activeSelf ? text["hide"] : text["show"];
            void ToggleStick()
            {
                joystick.gameObject.SetActive(!joystick.gameObject.activeSelf);
                UpdateLabel();
            }
            UpdateLabel();
            var language = ui.Button(card, UiId.HudMenus_Settings_Language, () =>
            {
                Close();
                text.Toggle();
                Settings();
            }, sound: Sound.Toggle);
            ui.Label(language, UiId.HudMenus_Settings_Label2, text["language"]);
            var tutorial = ui.Button(card, UiId.HudMenus_Settings_Tutorial, () =>
            {
                model.Tutorial.Toggle();
                Close();
                Settings();
            }, sound: Sound.Toggle);
            ui.Label(tutorial, UiId.HudMenus_Settings_Coachdisable, text[model.Tutorial.Enabled ? "coach.disable" : "coach.enable"]);
            bool removal=RemovalOption(card);
            var resume = ui.Button(card, UiId.HudMenus_Settings_Resume, Close, x: removal?158:0, width: removal?212:414);
            ui.Label(resume, UiId.HudMenus_Settings_Label3, text["resume"], width: removal?198:390, size: removal?22:30);
        }

        public void CarouselObjective()
        {
            var p = model.Config.playground;
            var card = Window(text["yard.carousel"],Glyph.Carousel);
            if(yard.CleanupNeeded){
                ui.Item(card, UiId.HudMenus_CarouselObjective_Item, Cargo.Cardboard);
                ui.Label(card, UiId.HudMenus_CarouselObjective_YardboxesLeft, text.Format("yard.boxesLeft",yard.BoxesLeft)).color=Mint;
                ui.Label(card, UiId.HudMenus_CarouselObjective_YardstartRide, text["yard.startRide"]);
                var path=ui.Button(card, UiId.HudMenus_CarouselObjective_Path, ()=>{
                    navigation.Choose(null);
                    Close();
                });
                ui.Label(path, UiId.HudMenus_CarouselObjective_Yardpath, text["yard.path"]);
                return;
            }
            ui.Item(card, UiId.HudMenus_CarouselObjective_Item2, Cargo.Bottle);
            ui.Label(card, UiId.HudMenus_CarouselObjective_Label, $"×{p.inputPerUnit} →");
            ui.Item(card, UiId.HudMenus_CarouselObjective_Item3, Cargo.Flakes);
            ui.Label(card, UiId.HudMenus_CarouselObjective_Label2, $"×{p.inputPerUnit} →");
            ui.Item(card, UiId.HudMenus_CarouselObjective_Item4, Cargo.Block);
            ui.Label(card, UiId.HudMenus_CarouselObjective_Label3, $"→ {yard.State.installed}/{p.seats}");
            ui.Label(card, UiId.HudMenus_CarouselObjective_Yardrecipe, text["yard.recipe"]);
            bool sell = yard.State.mode == PlasticMode.Sell;
            var guide = ui.Button(card, UiId.HudMenus_CarouselObjective_Guide, () =>
            {
                if (sell) yard.Route(PlasticMode.Auto);
                navigation.Choose(null);
                Close();
            });
            ui.Label(guide, UiId.HudMenus_CarouselObjective_YardautoPath, text[sell ? "yard.autoPath" : "yard.path"]);
        }

        public void ParkObjective(ParkSession park, string progress)
        {
            var card = Window(text["park.name"], Glyph.Trees);
            ui.Label(card, UiId.HudMenus_ParkObjective_Label, progress);
            ui.Label(card, UiId.HudMenus_ParkObjective_Label2, text[park.ObjectiveHint]);
            var resume = ui.Button(card, UiId.HudMenus_ParkObjective_Resume, Close);
            ui.Label(resume, UiId.HudMenus_ParkObjective_Label3, text["resume"]);
        }

        public void Shop() => Catalog(CatalogTab.Shop);
        public void Team() => Catalog(CatalogTab.Team);
        public void Order() => Catalog(CatalogTab.Orders);

        public void TrackLitter(int area)
        {
            bool cancel = upkeep.CleanupArea==area;
            navigation.Choose(null);
            upkeep.TrackLitter(cancel ? -1 : area);
            Close();
        }

        enum CatalogTab { Shop, Team, Orders, Equipment, Develop }

        void DrawEquipment(RectTransform card)
        {
            int unlocked = Offers.UnlockedGear;
            foreach (Gear gear in System.Enum.GetValues(typeof(Gear)))
            {
                int level=model.Level(gear);
                var tier=ShiftModel.Tier(model.Config,level+1);
                int y=78-95*(int)gear;
                var row=ui.Icon(card, UiId.HudMenus_DrawEquipment_Row, y: y).rectTransform;
                string value=gear switch
                {
                    Gear.Pack => $"{model.Slots} → {tier?.slots ?? model.Slots}",
                    Gear.Helper => $"{model.HelperSlots} → {tier?.helperSlots ?? model.HelperSlots}",
                    Gear.Radius => $"{model.Radius:0.#} → {tier?.radius ?? model.Radius:0.#}",
                    _ => $"{model.PullSpeed:0.#} → {tier?.speed ?? model.PullSpeed:0.#}"
                };
                ui.Label(row, UiId.HudMenus_DrawEquipment_Label, text["gear."+gear]);
                ui.Label(row, UiId.HudMenus_DrawEquipment_Gearmax, tier==null ? text["gear.max"] : value).color=Mint;
                ui.Label(row, UiId.HudMenus_DrawEquipment_Label2, $"{level}/{model.Config.equipment.Length}");
                if (tier==null) continue;
                if (level>=unlocked)
                {
                    ui.Label(row, UiId.HudMenus_DrawEquipment_Gearlock, text["gear.lock"+level]).color=Gold;
                    continue;
                }
                var buy=ui.Button(row, UiId.HudMenus_DrawEquipment_Buy, () =>
                {
                    if (!Offers.PurchaseGear(gear)) return;
                    menuBreak=AdBreak.Shop;
                    Close();
                    Catalog(CatalogTab.Equipment);
                });
                buy.GetComponent<Button>().interactable=model.Cash>=tier.cost;
                ui.Label(buy, UiId.HudMenus_DrawEquipment_Label3, text.Format("cash",tier.cost));
            }
        }

        void Catalog(CatalogTab tab, Product? focus=null)
        {
            Open();
            SetShade(new Color(.02f,.05f,.17f,.64f));
            var card = ui.Icon(overlay, UiId.HudMenus_Catalog_Card).rectTransform;
            card.name = "Catalog";
            ui.Icon(card, UiId.HudMenus_Catalog_Icon, glyph: tab==CatalogTab.Team?Glyph.Team:Glyph.Market);
            ui.Label(card, UiId.HudMenus_Catalog_Catalogtitle, text["catalog.title"]).color=Color.white;
            var offers=ui.Button(card, UiId.HudMenus_Catalog_Offers, ()=>{Close();Store();});
            ui.Icon(offers, UiId.HudMenus_Catalog_Coin);
            ui.Label(offers, UiId.HudMenus_Catalog_Label, text.Format("cash",model.Cash));
            ui.Label(offers, UiId.HudMenus_Catalog_Label2, "+").color=Mint;
            CloseButton(card,35);

            void Tab(CatalogTab id,string key,int x)
            {
                var button = ui.Button(card, UiId.HudMenus_Catalog_Button, () =>
                {
                    if (id==tab) return;
                    Close();
                    Catalog(id);
                }, glyph: id==tab ? Glyph.Work : Glyph.Paper, x: x);
                ui.Label(button, UiId.HudMenus_Catalog_Label3, text[key]).color = id==tab ? HudFactory.Ink : HudFactory.Pine;
            }
            Tab(CatalogTab.Shop,"shop",-312);
            Tab(CatalogTab.Equipment,"gear.title",-156);
            Tab(CatalogTab.Team,"team",0);
            Tab(CatalogTab.Orders,"catalog.orders",156);
            Tab(CatalogTab.Develop,"dev.title",312);
            if(tab==CatalogTab.Develop){ DrawDevelopment(card); return; }
            if (tab==CatalogTab.Equipment) { DrawEquipment(card); return; }
            if (tab==CatalogTab.Orders)
            {
                var body = ui.Rect(card, UiId.HudMenus_Catalog_Body);
                ui.Icon(body, UiId.HudMenus_Catalog_Work);
                ui.Icon(body, UiId.HudMenus_Catalog_Paper);
                if (delivery.Available) DrawOrder(body);
                else
                {
                    ui.Item(body, UiId.HudMenus_Catalog_Item, Cargo.Crate);
                    ui.Label(body, UiId.HudMenus_Catalog_Catalogcontract, text["catalog.contract"]);
                    ui.Label(body, UiId.HudMenus_Catalog_CatalogcontractLock, text["catalog.contractLock"]).color = Gold;
                }
                return;
            }
            DrawProducts(card,tab==CatalogTab.Team,focus);
        }

        static readonly Color Gold = HudFactory.Ochre;
        static readonly Color Mint = HudFactory.Pine;

        void DrawProducts(RectTransform card,bool team,Product? focus)
        {
            const int step=118;
            var viewport=ui.Rect(card, UiId.HudMenus_DrawProducts_Viewport, height: 3*step);
            viewport.GetComponent<Image>().color=Color.clear;
            var content=ui.Rect(viewport, UiId.HudMenus_DrawProducts_Content);
            content.pivot=HudFactory.Top;
            var scroll=viewport.GetComponent<ScrollRect>();
            scroll.horizontal=false;
            scroll.viewport=viewport;
            scroll.content=content;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity=step;
            int count=0, first=-1;
            if(team && yard.Active && yard.Built){
                var row=ui.Icon(content, UiId.HudMenus_DrawProducts_Row, y: -step*(count+.5f)).rectTransform;
                ui.Icon(row, UiId.HudMenus_DrawProducts_Porter);
                ui.Label(row, UiId.HudMenus_DrawProducts_Portertitle, text["porter.title"]).color=Gold;
                ui.Label(row, UiId.HudMenus_DrawProducts_Porterroute, text["porter.route"]);
                if(factory.State.porterHired){
                    ui.Label(row, UiId.HudMenus_DrawProducts_Porterhired, text["porter.hired"]).color=Mint;
                } else {
                    if(!focus.HasValue) first=count;
                    int cost=model.Config.factory.porterCost;
                    var hire=ui.Button(row, UiId.HudMenus_DrawProducts_Hire, ()=>{
                        if(factory.Porter.Hire()){ menuBreak=AdBreak.Shop; Close(); }
                    });
                    hire.GetComponent<Button>().interactable=model.Cash>=cost;
                    ui.Label(hire, UiId.HudMenus_DrawProducts_Label, text.Format("hire",cost));
                }
                count++;
            }
            if(team && yard.State.salvageOpen){
                var row=ui.Icon(content, UiId.HudMenus_DrawProducts_Row2, y: -step*(count+.5f)).rectTransform;
                ui.Icon(row, UiId.HudMenus_DrawProducts_Forklift);
                ui.Label(row, UiId.HudMenus_DrawProducts_Haulname, text["haul.name"]).color=Gold;
                ui.Label(row, UiId.HudMenus_DrawProducts_Haulroute, text["haul.route"]);
                if(yard.State.haulerHired){
                    ui.Label(row, UiId.HudMenus_DrawProducts_Hauljobs, text.Format("haul.jobs",salvage.Hauler.Count)).color=Mint;
                } else {
                    if(!focus.HasValue && first<0) first=count;
                    int cost=model.Config.salvage.haulerCost;
                    var hire=ui.Button(row, UiId.HudMenus_DrawProducts_Hire2, ()=>{
                        if(salvage.Hauler.Hire()){ menuBreak=AdBreak.Shop; Close(); }
                    });
                    hire.GetComponent<Button>().interactable=model.Cash>=cost;
                    ui.Label(hire, UiId.HudMenus_DrawProducts_Label2, text.Format("hire",cost));
                }
                count++;
            }
            foreach(var id in UpgradeCatalog.Products)
            {
                var item=Offers.Get(id);
                if (item.Team!=team) continue;
                if (focus.HasValue ? focus.Value==id : !item.Owned && first<0) first=count;
                var row=ui.Icon(content, UiId.HudMenus_DrawProducts_Row3, y: -step*(count+.5f));
                row.color=item.Owned || item.Open ? Color.white : new Color32(228,231,238,255);
                DrawProduct(row.rectTransform,item);
                count++;
            }
            content.sizeDelta=new Vector2(780,count*step);
            int pages=count-3;
            if (pages<=0) return;
            content.anchoredPosition=new Vector2(0,step*Mathf.Clamp(first<0 ? pages : first,0,pages));
            var track=ui.Rect(card, UiId.HudMenus_DrawProducts_Track);
            track.GetComponent<Image>().color=new Color32(223,198,159,255);
            var thumb=ui.Rect(track, UiId.HudMenus_DrawProducts_Thumb, height: 336f*3/count);
            thumb.GetComponent<Image>().color=new Color32(9,176,169,255);
            void UpdateThumb() => thumb.anchoredPosition=Vector2.up*(.5f-content.anchoredPosition.y/(pages*step))*(336-thumb.rect.height);
            scroll.onValueChanged.AddListener(_=>UpdateThumb());
            UpdateThumb();
        }

        void DrawProduct(RectTransform row,Offer item)
        {
            var id=item.Id;
            var district=id<=Product.Conveyor ? "district" : id==Product.Park ? "park.name" :
                id<=Product.Loader ? "yard.name" : "works.name";
            string title=id==Product.Pack ? text.Format("backpack",model.Config.backpackCapacity) : text["catalog."+id];
            var icon=id switch {
                Product.Pack=>Glyph.Pack, Product.Crusher=>Glyph.Crusher, Product.Assistant=>Glyph.Assistant,
                Product.Conveyor=>Glyph.Conveyor, Product.Park=>Glyph.Trees, Product.Press=>Glyph.Press,
                Product.Loader=>Glyph.Loader, Product.Sorter=>Glyph.Sorter, Product.Worker=>Glyph.Worker,
                _=>Glyph.Mold
            };
            ui.Icon(row, UiId.HudMenus_DrawProduct_Icon, glyph: icon);
            void Line(string value,float y,float h,int size,Color color){
                var line=ui.Label(row, UiId.HudMenus_DrawProduct_Line, value, y: y, height: h, size: size);
                line.alignment=TextAnchor.MiddleLeft;
                line.color=color;
            }
            Line(title,30,40,28,HudFactory.Ink);
            Line(text["catalog.info"+id],-5,44,19,HudFactory.Ink);
            Line(text[district]+"  ·  "+text.Format("cash",item.Cost),-35,27,17,Gold);
            if (item.Owned)
            {
                var stamp=ui.Icon(row, UiId.HudMenus_DrawProduct_Stamp);
                ui.Label(stamp.transform, UiId.HudMenus_DrawProduct_Catalogowned, "✓ "+text["catalog.owned"]).color=Mint;
                return;
            }
            string status=item.Requirement ??
                (item.Paid>0 ? "catalog.balance" : item.CanPay(model.Cash) ? "available" : "catalog.short");
            ui.Label(row, UiId.HudMenus_DrawProduct_Label, text.Format(status,item.Paid>0 ? item.Paid : item.Due-model.Cash,item.Due,
                model.Config.playground.pileSize)).color=item.Open && item.CanPay(model.Cash) ? Mint : Gold;
            Product? prerequisite=item.Requirement switch
            {
                "task.assistant"=>Product.Assistant, "catalog.worker"=>Product.Worker,
                "task.crusher"=>Product.Crusher, "catalog.press"=>Product.Press,
                "catalog.sort"=>Product.Sorter, _=>null
            };
            bool link=prerequisite.HasValue;
            bool gate=id==Product.Park && item.Open;
            if (!link && !gate && !item.CanPay(model.Cash))
            {
                ui.Label(row, UiId.HudMenus_DrawProduct_Catalogsave, text[item.Open ? "catalog.save" : "catalog.locked"]).color=HudFactory.Ink;
                return;
            }
            var action=ui.Button(row, UiId.HudMenus_DrawProduct_Action, () =>
            {
                Close();
                if (link) Catalog(item.Team ? CatalogTab.Shop : CatalogTab.Team,prerequisite);
                else if (gate) navigation.GuideToPark();
                else {
                    int before=model.Cash;
                    Offers.Purchase(id);
                    if(model.Cash<before) menuBreak=AdBreak.Shop;
                }
            });
            string key=link ? item.Team ? "catalog.toShop" : "catalog.toTeam" : gate ? "catalog.gate" :
                item.Due>model.Cash || item.Paid>0 ? "invest" : item.Team ? "hire" : "buy";
            ui.Label(action, UiId.HudMenus_DrawProduct_Label2, text.Format(key,Mathf.Min(item.Due,model.Cash)));
        }

        void DrawOrder(RectTransform card)
        {
            ui.Item(card, UiId.HudMenus_DrawOrder_Item, Cargo.Block);
            ui.Item(card, UiId.HudMenus_DrawOrder_Item2, Cargo.Crate);
            ui.Label(card, UiId.HudMenus_DrawOrder_Freightrecipe, text.Format("freight.recipe",model.Config.factory.blocksPerCrate));
            if (delivery.Loading)
            {
                ui.Label(card, UiId.HudMenus_DrawOrder_Freightstock, text.Format("freight.stock",delivery.State.loaded,delivery.Required,factory.State.crates));
                bool dock = delivery.Ready || factory.State.crates>0 || model.Carries(Cargo.Crate);
                string help = delivery.Ready ? text["trip.board"] : dock ? text["freight.dock"] :
                    text.Format("freight.make",factory.State.blocks,model.Config.factory.blocksPerCrate);
                ui.Label(card, UiId.HudMenus_DrawOrder_Label, help);
                var guide = ui.Button(card, UiId.HudMenus_DrawOrder_Guide, () =>
                {
                    upkeep.Select(-1);
                    Close();
                });
                ui.Label(guide, UiId.HudMenus_DrawOrder_Freightguide, text["freight.guide"]);
                int payout = delivery.Value + (delivery.State.backhaul ? delivery.Bonus : 0);
                ui.Label(card, UiId.HudMenus_DrawOrder_Ordertotal, text.Format("order.total",payout)).color = Gold;
                return;
            }
            ui.Label(card, UiId.HudMenus_DrawOrder_Tripoffer, text.Format("trip.offer",delivery.Required,delivery.Value));
            void Accept(bool backhaul) { upkeep.Select(-1); Close(); delivery.Accept(backhaul); }
            var full = ui.Button(card, UiId.HudMenus_DrawOrder_Full, ()=>Accept(true));
            ui.Label(full, UiId.HudMenus_DrawOrder_Orderfull, text.Format("order.full",delivery.Value+delivery.Bonus));
            if (delivery.State.completed == 0)
                ui.Label(card, UiId.HudMenus_DrawOrder_Orderfirst, text.Format("order.first",delivery.Bonus,model.Config.delivery.cardboard,model.Config.delivery.glass));
            else
            {
                var direct = ui.Button(card, UiId.HudMenus_DrawOrder_Direct, ()=>Accept(false));
                ui.Label(direct, UiId.HudMenus_DrawOrder_Orderdirect, text.Format("order.direct",delivery.Value));
            }
        }
    }
}
