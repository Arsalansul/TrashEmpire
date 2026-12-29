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

        void Open()
        {
            position = camera.transform.position;
            rotation = camera.transform.rotation;
            zoom = camera.orthographicSize;
            play.gameObject.SetActive(false);
            overlay = ui.Rect(root, "Overlay", HudFactory.Center, 0, 0, 0, 0);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
        }

        internal RectTransform Districts(string title,bool work=true,Glyph icon=Glyph.Gift,bool spacious=false)
        {
            Open();
            overlay.gameObject.AddComponent<Image>().color = new Color(.02f, .05f, .17f, .65f);
            float height=spacious?610:486;
            float y=height/2-39;
            var card = ui.Icon(overlay,Glyph.Plate,0,0,842,height).rectTransform;
            ui.Frame(card,spacious?232:y,spacious?158:88);
            if(!spacious) ui.Icon(card,work?Glyph.Helmet:icon,-351,y,72,72);
            ui.Label(card,title,0,y+3,670,64,42).color=Color.white;
            CloseButton(card,39);
            return card;
        }

        RectTransform Window(string title, Glyph icon, bool closable=true)
        {
            Open();
            var shade = overlay.gameObject.AddComponent<Image>();
            shade.color = new Color(.02f, .05f, .17f, .58f);
            var card = ui.Icon(overlay, Glyph.Plate, 0, 0, 580, 370).rectTransform;
            ui.Frame(card,143,88);
            ui.Icon(card, icon, -225, 143, 70, 70);
            ui.Label(card, title, 0, 143, 335, 66, 37).color=Color.white;
            if(closable) CloseButton(card,42);
            return card;
        }

        void CloseButton(RectTransform panel,float offset=50)
        {
            var close = ui.Button(panel, Vector2.one, -53, -offset, 69,65,Close,Glyph.Coral);
            ui.Icon(close, Glyph.Close, 0, 0, 38, 38);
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
                var row = ui.Button(card,HudFactory.Center,0,48-i*49,500,48,() =>
                {
                    model.TogglePickup(option);
                    Draw();
                },i == 0 ? Glyph.Work : Glyph.Plate, Sound.Toggle);
                ui.Label(row,text[keys[i]],-72,0,312,46,23);
                states[i] = ui.Label(row,"",155,0,145,46,23);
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
            long now=CityUpkeep.Now;
            upkeep.RefreshRequests(now);
            var card=Districts(text["jobs.title"]);
            showingRequests=true;
            var back=ui.Button(card,HudFactory.Center,-253,204,123,48,()=>{Close();Map();});
            ui.Label(back,text["nav.title"],0,0,120,44,17);
            ui.Label(card,text["jobs.help"],0,130,790,35,17).color=Gold;
            for(int i=0;i<DistrictRequests.Areas;i++){
                int area=i;
                waits[i]=null;
                var row=ui.Icon(card,Glyph.Paper,0,87-i*48,795,48).rectTransform;
                var job=upkeep.Requests.slots[i];
                bool video=job?.Ready==true && OffersDouble(ClaimVideo.Request);
                ui.Label(row,text[i<5?"civic.area"+i:i==5?"scrap.yard":"scrap.airport"],video?-309:-295,0,video?165:194,42,19);
                if(job==null || job.goal==0){
                    if(job!=null && job.next>now)
                        waits[i]=ui.Label(row,"",84,0,548,42,19);
                    else ui.Label(row,text["jobs.lock"+i],84,0,548,42,18).color=Color.gray;
                    continue;
                }
                ui.Label(row,text["jobs."+job.kind],video?-107:-43,0,video?228:298,42,19);
                ui.Label(row,job.progress+"/"+job.goal,video?50:162,0,video?80:107,42,20).color=job.Ready ? Mint : HudFactory.Ink;
                if(!job.Ready){
                    ui.Label(row,text.Format("cash",job.reward),302,0,160,42,20).color=Gold;
                    continue;
                }
                RewardButtons(row,ClaimVideo.Request,job.reward,
                    ()=>yard.State.ClaimRequest(area,model,CityUpkeep.Now),Requests,video?242:302,0,video?296:176,46);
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
            ui.Label(card,text["civic.area"+area]+" · "+text["risk.name"+target],0,122,766,48,29).color=Gold;
            ui.Label(card,text.Format("risk.before",p.critical,DistrictAlerts.Loss(text,target,p)),0,57,750,80,24);
            ui.Label(card,text.Format("risk.future",upkeep.RepairCost(area),p.collapseSeconds/60f,upkeep.RebuildCost(area)),0,-25,750,70,22).color=Gold;
            ui.Label(card,text["risk.clean"],0,-92,764,54,21).color=Mint;
            bool guide=!delivery.Driving && upkeep.State.districts[area].Count>0;
            var go=ui.Button(card,HudFactory.Center,0,-168,350,68,()=>{
                if(guide){
                    navigation.Choose(null);
                    upkeep.Select(-1);
                    upkeep.TrackLitter(area);
                }
                Close();
            });
            ui.Label(go,text[guide?"yard.path":"resume"],0,0,330,54,23);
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
            ui.Label(card,text["civic.area"+area]+" · "+damage,0,126,770,44,27).color=Gold;
            ui.Label(card,lesson?text.Format("risk.lessonWhy",p.critical):text[site],0,78,764,52,21);
            ui.Label(card,DistrictAlerts.Loss(text,id,p),0,27,756,52,23).color=Gold;
            string details=district.ruined ? text.Format("decay.help",Mathf.CeilToInt(upkeep.Duration(area)-district.rebuildWork)) :
                text.Format("risk.deadline",seconds/60,seconds%60,upkeep.RebuildCost(area),p.repairSeconds,p.rebuildSeconds);
            ui.Label(card,details,0,-42,760,84,22).color=Mint;
            ui.Label(card,lesson?text[site]:text["risk.keep"],0,-106,762,40,18);
            var walk=ui.Button(card,HudFactory.Center,-183,-173,340,68,() =>
            {
                if (!delivery.Driving && upkeep.Target!=area)
                {
                    navigation.Choose(null);
                    upkeep.Select(area);
                }
                Close();
            });
            ui.Label(walk,text[delivery.Driving || upkeep.Work>0 && upkeep.Target==area ? "resume" : "yard.path"],0,0,232,52,21);
            int cost=upkeep.RepairCost(area);
            var pay=ui.Button(card,HudFactory.Center,183,-173,340,68,() =>
            {
                if (upkeep.Service(area)) Close();
            });
            pay.GetComponent<Button>().interactable=model.Cash>=cost;
            ui.Label(pay,text.Format(district.ruined?"risk.restore":"repair.instant",cost),0,0,320,52,21);
        }

        public void Collection(int selected)
        {
            var card=Window(text["cars.title"],Glyph.Gear);
            for(int i=0;i<3;i++){
                int x=(i-1)*177;
                bool owned=salvage.Collected(i);
                var tile=ui.Icon(card,Glyph.Plate,x,12,172,118).rectTransform;
                Color paint=i==0 ? new Color32(235,77,52,255) : i==1 ? new Color32(45,165,255,255) : new Color32(142,206,46,255);
                if(!owned && !salvage.Rare(i)) paint=Color.gray;
                void Shape(float px,float py,float w,float h,Color color){
                    var image=ui.Icon(tile,Glyph.Plate,px,py,w,h);
                    image.sprite=null;
                    image.color=color;
                }
                Shape(-5,29,i==1?70:54,22,paint);
                Shape(-5,28,i==1?61:46,14,new Color32(181,232,248,255));
                Shape(-9,28,5,16,paint);
                Shape(0,13,110,i==2?23:17,paint);
                Shape(49,14,10,7,Color.yellow);
                for(int side=-1;side<=1;side+=2){
                    ui.Icon(tile,Glyph.Circle,side*34,5,23,23).color=Color.black;
                    ui.Icon(tile,Glyph.Circle,side*34,5,11,11).color=Color.white;
                }
                ui.Label(tile,text["cars.model"+i],0,-20,164,24,18).color=owned?Mint:HudFactory.Ink;
                ui.Label(tile,text[owned?"cars.owned":salvage.Rare(i)?"cars.here":"cars.wait"],0,-42,164,22,15).color=owned?Mint:Gold;
            }
            if(selected<0){
                ui.Label(card,text["cars.help"],0,-104,510,94,20);
                return;
            }
            int cost=model.Config.salvage.restorationCost;
            ui.Label(card,text["cars.model"+selected],0,-69,500,35,20).color=Gold;
            var strip=ui.Button(card,HudFactory.Center,-139,-122,230,60,()=>{Close();salvage.Act();});
            ui.Label(strip,text["cars.strip"],0,0,218,50,20);
            var restore=ui.Button(card,HudFactory.Center,121,-122,274,60,()=>{
                if(salvage.RestoreCar(selected)) Close();
            });
            restore.GetComponent<Button>().interactable=model.Cash>=cost;
            ui.Label(restore,text.Format("cars.restore",cost),0,0,264,54,18);
        }

        public void EastRequirements(bool airport)
        {
            var p=model.Config.salvage;
            int done=airport ? yard.State.vehicles : delivery.State.completed;
            int required=airport ? p.requiredCars : p.trips;
            int price=airport ? p.flightsCost : p.admission;
            var card=Window(text[airport ? "scrap.airport" : "scrap.yard"],Glyph.Map);
            ui.Label(card,text.Format(airport ? "scrap.cars" : "scrap.trips",Mathf.Min(done,required),required),
                -128,58,230,38,23).color=done>=required ? Mint : Gold;
            int missing=Mathf.Max(0,price-model.Cash);
            if (salvage.CanUnlock(airport))
            {
                ui.Label(card,text.Format("cash",model.Cash),122,58,260,38,22);
                ui.Label(card,text["east.ready"],0,4,520,54,25).color=Mint;
                ui.Label(card,text[airport ? "east.south" : "east.bridge"],0,-46,520,40,20);
                var unlock=ui.Button(card,HudFactory.Center,0,-115,458,62,() =>
                {
                    if (!salvage.TryUnlock(airport)) return;
                    Close();
                    navigation.GuideEast(airport);
                });
                ui.Label(unlock,text.Format("scrap.buy",price),0,0,430,52,24);
                return;
            }
            ui.Label(card,text.Format("scrap.buy",price),122,58,260,38,22).color=missing==0 ? Mint : Gold;
            bool needsYard=airport && !yard.State.salvageOpen;
            bool needsOrders=!airport && (done<required || missing>0);
            bool needsScrap=airport && (done<required || missing>0 || yard.State.scrapStep!=0);
            string help=needsYard ? "east.first" : !navigation.EastReachable ? "yard.finish" :
                !delivery.Available ? "east.factory" : airport ? "east.cars" : "east.trips";
            ui.Label(card,text[help],0,0,525,76,21);
            ui.Label(card,missing>0 ? text.Format("east.missing",missing) :
                text[airport ? "east.south" : "east.bridge"],0,-52,520,36,20).color=missing>0 ? Gold : Mint;
            string next=needsYard ? "scrap.yard" : !navigation.EastReachable || !delivery.Available ? "resume" :
                needsOrders ? "catalog.orders" : needsScrap ? "scrap.yard" : "east.gate";
            var button=ui.Button(card,HudFactory.Center,0,-115,458,62,() =>
            {
                Close();
                if(needsYard) EastRequirements(false);
                else if(navigation.EastReachable && delivery.Available)
                {
                    if(needsOrders) Order();
                    else navigation.GuideEast(airport && !needsScrap);
                }
            });
            ui.Label(button,text[next],0,0,430,52,24);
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
            ui.Label(card,text.Format("city.balance",model.Cash),-225,129,308,33,19);
            ui.Label(card,text["city.permanent"],160,129,456,33,17).color=Mint;
            int completed=state.Completed(p);
            int left=state.Remaining(trips);
            bool active=state.Complete(p) && left>0;
            for(int i=0;i<ProjectProgress.Total;i++)
            {
                int id=i;
                var row=ui.Button(card,HudFactory.Center,0,active?68-i*80:78-i*66,786,active?79:65,()=>{ Close(); Preview(id); },Glyph.Paper);
                ui.Icon(row,(Glyph)((int)Glyph.Fountain+i),-338,1,active?76:63,active?76:63);
                ui.Label(row,text["city.site"+i],-63,14,460,31,25).alignment=TextAnchor.MiddleLeft;
                var effect=ui.Label(row,ProjectEffect(i),-63,-13,460,27,18);
                effect.alignment=TextAnchor.MiddleLeft;
                bool done=state.Built(p,i);
                var badge=ui.Icon(row,done?Glyph.Stamp:Glyph.Work,275,1,201,45).rectTransform;
                if(done) badge.localRotation=Quaternion.Euler(0,0,4);
                ui.Label(badge,done ? "✓ "+text["city.done"] :
                    text.Format("city.paid",state.Paid(i),p.Cost(i)),0,0,187,40,22).color=done?Mint:HudFactory.Ink;
            }
            bool paused=model.Residents.districts[3].AmenityDown;
            string info = paused ? text.Format("civic.paused",left) :
                !state.Complete(p) ? text.Format("city.goal",completed,ProjectProgress.Total) : left>0 ? text.Format("city.left",left) :
                text.Format("city.festival",p.festivalCost,p.festivalTrips);
            int eventY=active?-176:-127;
            ui.Icon(card,Glyph.Stamp,0,eventY,786,active?88:80);
            ui.Icon(card,Glyph.Party,-346,eventY,65,65);
            ui.Label(card,info,26,eventY+16,680,33,21);
            ui.Label(card,text.Format("city.benefit",model.Config.residents.amenityReduction),26,eventY-17,686,32,18).color=paused ? Color.gray : Mint;
            if (!state.Complete(p))
                ui.Label(card,text.Format("city.terms",p.festivalCost,p.festivalTrips),0,-194,740,49,18);
            if (!state.Complete(p) || left>0) return;
            for (int i=0;i<2;i++)
            {
                bool blue = i==1;
                var button = ui.Button(card,HudFactory.Center,blue ? 181 : -181,-197,340,56,() =>
                {
                    if (state.Celebrate(model,trips,blue)) { Close(); play.gameObject.SetActive(false); opening.Begin(3); }
                });
                button.GetComponent<Button>().interactable = model.Cash>=p.festivalCost;
                ui.Label(button,text[blue ? "city.blue" : "city.gold"],0,0,320,50,21);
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
            var card = ui.Icon(overlay,Glyph.Plate,218,0,405,404,new Vector2(0,.5f)).rectTransform;
            ui.Frame(card,164,80);
            ui.Label(card,text["city.site"+id],0,164,350,50,26).color=Color.white;
            ui.Label(card,ProjectEffect(id),0,104,370,39,20).color=Mint;
            ui.Label(card,text.Format("city.effect"+id,p.rideMultiplier),0,62,374,46,17);
            var paid = ui.Label(card,"",0,15,370,38,20);
            var back = ui.Button(card,HudFactory.Center,0,-141,354,60,()=>{ Close(); Projects(); });
            ui.Label(back,text["city.projects"],0,0,330,50,22);
            for (int i=0;i<2;i++)
            {
                bool full = i==1;
                var pay = ui.Button(card,HudFactory.Center,full ? 92 : -92,-56,179,72,() =>
                {
                    if (!state.Fund(model,delivery.State.completed,id,full)) return;
                    Close();
                    if (state.Built(p,id)) { play.gameObject.SetActive(false); opening.Begin(id); }
                    else Preview(id);
                });
                int due = p.Cost(id)-state.Paid(id);
                int amount = Mathf.Min(model.Cash,full ? due : Mathf.Min(due,p.installment));
                pay.gameObject.SetActive(due>0 && (!full || amount>p.installment));
                pay.GetComponent<Button>().interactable = amount>0;
                ui.Label(pay,text.Format("invest",amount),0,0,168,60,20);
            }
            paid.text = state.Built(p,id) ? text["city.done"] :
                text.Format("city.paid",state.Paid(id),p.Cost(id))+" · "+text.Format("cash",model.Cash);
        }

        bool volumeEdited;

        void VolumeRow(RectTransform card, string key, float y, float gain, System.Action<float> apply)
        {
            ui.Label(card,text[key],-172,y,138,44,24);
            var percent = ui.Label(card,"",215,y,88,44,23);
            var row = ui.Rect(card,key,HudFactory.Center,30,y,254,58);
            row.gameObject.AddComponent<Image>().color = Color.clear;
            ui.Rect(row,"Track",HudFactory.Center,0,0,224,10).gameObject.AddComponent<Image>().color =
                new Color32(10,20,51,255);
            var rail = ui.Rect(row,"Rail",HudFactory.Center,0,0,224,10);
            var fill = ui.Rect(rail,"Fill",HudFactory.Center,0,0,0,0);
            fill.gameObject.AddComponent<Image>().color = new Color32(123,236,91,255);
            var handle = ui.Icon(rail,Glyph.Circle,0,0,34,24);
            var slider = row.gameObject.AddComponent<Slider>();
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
            var stick = ui.Button(card, HudFactory.Center, 0, 4, 414, 63, ToggleStick, sound: Sound.Toggle);
            label = ui.Label(stick, "", 0, 0, 400, 56, 29);
            void UpdateLabel() => label.text = joystick.gameObject.activeSelf ? text["hide"] : text["show"];
            void ToggleStick()
            {
                joystick.gameObject.SetActive(!joystick.gameObject.activeSelf);
                UpdateLabel();
            }
            UpdateLabel();
            var language = ui.Button(card, HudFactory.Center, 0, -66, 414, 63, () =>
            {
                Close();
                text.Toggle();
                Settings();
            }, sound: Sound.Toggle);
            ui.Label(language, text["language"], 0, 0, 400, 49, 28);
            var tutorial = ui.Button(card, HudFactory.Center, 0, -136, 414, 63, () =>
            {
                model.Tutorial.Toggle();
                Close();
                Settings();
            }, sound: Sound.Toggle);
            ui.Label(tutorial, text[model.Tutorial.Enabled ? "coach.disable" : "coach.enable"], 0, 0, 400, 49, 26);
            bool removal=RemovalOption(card);
            var resume = ui.Button(card,HudFactory.Center,removal?158:0,-206,removal?212:414,63,Close);
            ui.Label(resume,text["resume"],0,0,removal?198:390,49,removal?22:30);
        }

        public void CarouselObjective()
        {
            var p = model.Config.playground;
            var card = Window(text["yard.carousel"],Glyph.Carousel);
            if(yard.CleanupNeeded){
                ui.Item(card,Cargo.Cardboard,-153,54,44);
                ui.Label(card,text.Format("yard.boxesLeft",yard.BoxesLeft),28,54,302,46,25).color=Mint;
                ui.Label(card,text["yard.startRide"],0,-20,532,102,21);
                var path=ui.Button(card,HudFactory.Center,0,-111,454,63,()=>{
                    navigation.Choose(null);
                    Close();
                });
                ui.Label(path,text["yard.path"],0,0,430,49,25);
                return;
            }
            ui.Item(card,Cargo.Bottle,-185,54,44);
            ui.Label(card,$"×{p.inputPerUnit} →",-120,54,82,40,25);
            ui.Item(card,Cargo.Flakes,-52,54,44);
            ui.Label(card,$"×{p.inputPerUnit} →",15,54,82,40,25);
            ui.Item(card,Cargo.Block,85,54,44);
            ui.Label(card,$"→ {yard.State.installed}/{p.seats}",170,54,116,40,25);
            ui.Label(card,text["yard.recipe"],0,-20,530,94,22);
            bool sell = yard.State.mode == PlasticMode.Sell;
            var guide = ui.Button(card,HudFactory.Center,0,-111,454,63,() =>
            {
                if (sell) yard.Route(PlasticMode.Auto);
                navigation.Choose(null);
                Close();
            });
            ui.Label(guide,text[sell ? "yard.autoPath" : "yard.path"],0,0,430,49,25);
        }

        public void ParkObjective(ParkSession park, string progress)
        {
            var card = Window(text["park.name"], Glyph.Trees);
            ui.Label(card,progress,0,51,500,48,27);
            ui.Label(card,text[park.ObjectiveHint],0,-17,502,84,23);
            var resume = ui.Button(card,HudFactory.Center,0,-111,414,63,Close);
            ui.Label(resume,text["resume"],0,0,390,49,30);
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
                var row=ui.Icon(card,Glyph.Paper,0,y,770,90).rectTransform;
                string value=gear switch
                {
                    Gear.Pack => $"{model.Slots} → {tier?.slots ?? model.Slots}",
                    Gear.Helper => $"{model.HelperSlots} → {tier?.helperSlots ?? model.HelperSlots}",
                    Gear.Radius => $"{model.Radius:0.#} → {tier?.radius ?? model.Radius:0.#}",
                    _ => $"{model.PullSpeed:0.#} → {tier?.speed ?? model.PullSpeed:0.#}"
                };
                ui.Label(row,text["gear."+gear],-193,15,364,38,24);
                ui.Label(row,tier==null ? text["gear.max"] : value,-193,-20,360,34,21).color=Mint;
                ui.Label(row,$"{level}/{model.Config.equipment.Length}",49,0,90,44,24);
                if (tier==null) continue;
                if (level>=unlocked)
                {
                    ui.Label(row,text["gear.lock"+level],233,0,270,74,20).color=Gold;
                    continue;
                }
                var buy=ui.Button(row,HudFactory.Center,233,0,240,64,() =>
                {
                    if (!Offers.PurchaseGear(gear)) return;
                    menuBreak=AdBreak.Shop;
                    Close();
                    Catalog(CatalogTab.Equipment);
                });
                buy.GetComponent<Button>().interactable=model.Cash>=tier.cost;
                ui.Label(buy,text.Format("cash",tier.cost),0,0,220,48,26);
            }
        }

        void Catalog(CatalogTab tab, Product? focus=null)
        {
            Open();
            overlay.gameObject.AddComponent<Image>().color = new Color(.02f,.05f,.17f,.64f);
            var card = ui.Icon(overlay,Glyph.Plate,0,0,840,568).rectTransform;
            card.name = "Catalog";
            ui.Frame(card,249,80);
            ui.Icon(card,tab==CatalogTab.Team?Glyph.Team:Glyph.Market,-358,255,86,86);
            ui.Label(card,text["catalog.title"],-105,251,407,66,39).color=Color.white;
            var offers=ui.Button(card,HudFactory.Center,222,249,211,59,()=>{Close();Store();},Glyph.Plate);
            ui.Icon(offers,Glyph.Coin,-74,1,53,53);
            ui.Label(offers,text.Format("cash",model.Cash),9,2,119,46,26);
            ui.Label(offers,"+",83,2,35,45,34).color=Mint;
            CloseButton(card,35);

            void Tab(CatalogTab id,string key,int x)
            {
                var button = ui.Button(card,HudFactory.Center,x,158,150,55,() =>
                {
                    if (id==tab) return;
                    Close();
                    Catalog(id);
                },id==tab ? Glyph.Work : Glyph.Paper);
                ui.Label(button,text[key],0,0,146,51,22).color = id==tab ? HudFactory.Ink : HudFactory.Pine;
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
                var body = ui.Rect(card,"Orders",HudFactory.Center,0,-64,760,360);
                ui.Icon(body,Glyph.Work,0,0,790,402);
                ui.Icon(body,Glyph.Paper,0,0,774,388);
                if (delivery.Available) DrawOrder(body);
                else
                {
                    ui.Item(body,Cargo.Crate,0,77,80);
                    ui.Label(body,text["catalog.contract"],0,-16,680,84,26);
                    ui.Label(body,text["catalog.contractLock"],0,-108,680,72,23).color = Gold;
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
            var viewport=ui.Rect(card,"Offers",HudFactory.Center,0,-58,784,3*step);
            viewport.gameObject.AddComponent<Image>().color=Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var content=ui.Rect(viewport,"Content",HudFactory.Top,0,0,780,0);
            content.pivot=HudFactory.Top;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal=false;
            scroll.viewport=viewport;
            scroll.content=content;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity=step;
            int count=0, first=-1;
            if(team && yard.Active && yard.Built){
                var row=ui.Icon(content,Glyph.Paper,0,-step*(count+.5f),770,112,HudFactory.Top).rectTransform;
                ui.Icon(row,Glyph.Porter,-326,0,90,90);
                ui.Label(row,text["porter.title"],-48,26,430,40,24).color=Gold;
                ui.Label(row,text["porter.route"],-48,-20,430,57,18);
                if(factory.State.porterHired){
                    ui.Label(row,text["porter.hired"],275,0,184,64,20).color=Mint;
                } else {
                    if(!focus.HasValue) first=count;
                    int cost=model.Config.factory.porterCost;
                    var hire=ui.Button(row,HudFactory.Center,275,0,188,64,()=>{
                        if(factory.Porter.Hire()){ menuBreak=AdBreak.Shop; Close(); }
                    });
                    hire.GetComponent<Button>().interactable=model.Cash>=cost;
                    ui.Label(hire,text.Format("hire",cost),0,0,174,55,21);
                }
                count++;
            }
            if(team && yard.State.salvageOpen){
                var row=ui.Icon(content,Glyph.Paper,0,-step*(count+.5f),770,112,HudFactory.Top).rectTransform;
                ui.Icon(row,Glyph.Forklift,-326,0,90,90);
                ui.Label(row,text["haul.name"],-48,23,430,42,24).color=Gold;
                ui.Label(row,text["haul.route"],-48,-22,430,46,18);
                if(yard.State.haulerHired){
                    ui.Label(row,text.Format("haul.jobs",salvage.Hauler.Count),275,0,190,80,19).color=Mint;
                } else {
                    if(!focus.HasValue && first<0) first=count;
                    int cost=model.Config.salvage.haulerCost;
                    var hire=ui.Button(row,HudFactory.Center,275,0,188,64,()=>{
                        if(salvage.Hauler.Hire()){ menuBreak=AdBreak.Shop; Close(); }
                    });
                    hire.GetComponent<Button>().interactable=model.Cash>=cost;
                    ui.Label(hire,text.Format("hire",cost),0,0,174,55,21);
                }
                count++;
            }
            foreach(var id in UpgradeCatalog.Products)
            {
                var item=Offers.Get(id);
                if (item.Team!=team) continue;
                if (focus.HasValue ? focus.Value==id : !item.Owned && first<0) first=count;
                var row=ui.Icon(content,Glyph.Paper,0,-step*(count+.5f),770,112,HudFactory.Top);
                row.color=item.Owned || item.Open ? Color.white : new Color32(228,231,238,255);
                DrawProduct(row.rectTransform,item);
                count++;
            }
            content.sizeDelta=new Vector2(780,count*step);
            int pages=count-3;
            if (pages<=0) return;
            content.anchoredPosition=new Vector2(0,step*Mathf.Clamp(first<0 ? pages : first,0,pages));
            var track=ui.Rect(card,"Scroll",HudFactory.Center,399,-58,6,336);
            track.gameObject.AddComponent<Image>().color=new Color32(223,198,159,255);
            var thumb=ui.Rect(track,"Position",HudFactory.Center,0,0,6,336f*3/count);
            thumb.gameObject.AddComponent<Image>().color=new Color32(9,176,169,255);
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
            ui.Icon(row,icon,-314,2,102,102);
            void Line(string value,float y,float h,int size,Color color){
                var line=ui.Label(row,value,-37,y,410,h,size);
                line.alignment=TextAnchor.MiddleLeft;
                line.color=color;
            }
            Line(title,30,40,28,HudFactory.Ink);
            Line(text["catalog.info"+id],-5,44,19,HudFactory.Ink);
            Line(text[district]+"  ·  "+text.Format("cash",item.Cost),-35,27,17,Gold);
            if (item.Owned)
            {
                var stamp=ui.Icon(row,Glyph.Stamp,273,0,187,56);
                ui.Label(stamp.transform,"✓ "+text["catalog.owned"],0,1,177,49,23).color=Mint;
                return;
            }
            string status=item.Requirement ??
                (item.Paid>0 ? "catalog.balance" : item.CanPay(model.Cash) ? "available" : "catalog.short");
            ui.Label(row,text.Format(status,item.Paid>0 ? item.Paid : item.Due-model.Cash,item.Due,
                model.Config.playground.pileSize),275,32,197,40,16).color=item.Open && item.CanPay(model.Cash) ? Mint : Gold;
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
                ui.Label(row,text[item.Open ? "catalog.save" : "catalog.locked"],275,-19,176,58,19).color=HudFactory.Ink;
                return;
            }
            var action=ui.Button(row,HudFactory.Center,275,-19,185,57,() =>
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
            ui.Label(action,text.Format(key,Mathf.Min(item.Due,model.Cash)),0,0,169,55,21);
        }

        void DrawOrder(RectTransform card)
        {
            ui.Item(card,Cargo.Block,-205,55,45);
            ui.Item(card,Cargo.Crate,205,55,45);
            ui.Label(card,text.Format("freight.recipe",model.Config.factory.blocksPerCrate),0,55,350,54,20);
            if (delivery.Loading)
            {
                ui.Label(card,text.Format("freight.stock",delivery.State.loaded,delivery.Required,factory.State.crates),0,105,510,45,22);
                bool dock = delivery.Ready || factory.State.crates>0 || model.Carries(Cargo.Crate);
                string help = delivery.Ready ? text["trip.board"] : dock ? text["freight.dock"] :
                    text.Format("freight.make",factory.State.blocks,model.Config.factory.blocksPerCrate);
                ui.Label(card,help,0,-14,510,74,20);
                var guide = ui.Button(card,HudFactory.Center,0,-152,460,66,() =>
                {
                    upkeep.Select(-1);
                    Close();
                });
                ui.Label(guide,text["freight.guide"],0,0,440,52,23);
                int payout = delivery.Value + (delivery.State.backhaul ? delivery.Bonus : 0);
                ui.Label(card,text.Format("order.total",payout),0,-80,508,44,22).color = Gold;
                return;
            }
            ui.Label(card,text.Format("trip.offer",delivery.Required,delivery.Value),0,106,530,50,29);
            void Accept(bool backhaul) { upkeep.Select(-1); Close(); delivery.Accept(backhaul); }
            var full = ui.Button(card,HudFactory.Center,0,-32,490,63,()=>Accept(true));
            ui.Label(full,text.Format("order.full",delivery.Value+delivery.Bonus),0,0,470,58,25);
            if (delivery.State.completed == 0)
                ui.Label(card,text.Format("order.first",delivery.Bonus,model.Config.delivery.cardboard,model.Config.delivery.glass),0,-127,535,100,23);
            else
            {
                var direct = ui.Button(card,HudFactory.Center,0,-122,490,63,()=>Accept(false));
                ui.Label(direct,text.Format("order.direct",delivery.Value),0,0,470,58,25);
            }
        }
    }
}
