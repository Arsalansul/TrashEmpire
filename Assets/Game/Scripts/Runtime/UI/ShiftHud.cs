using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class ShiftHud : System.IDisposable
    {
        public Transform Play => play;
        internal RectTransform ContextPanel { get; set; }
        internal bool ActionBusy => upkeep.Work>0 || salvage.Busy ||
            delivery.CanBoard || (delivery.AtDock && delivery.CanOrder);
        internal Rect PlayerBounds { get; private set; }
        public Transform Pack => bag;
        public Transform Money => wallet.transform.parent;
        readonly ShiftModel model;
        readonly Transform actor;
        readonly Camera camera;
        readonly HudFactory ui;
        readonly Canvas canvas;
        readonly RectTransform root, play, joystick, knob, bag, arrow;
        readonly Text wallet, district, progress, task, load, quest;
        readonly Image bottleHint, cargoHint;
        readonly RectTransform inventory;
        readonly HudMenus menus;
        public AdBreak TakeBreak()=>menus.TakeBreak();
        readonly CityPanel cityPanel;
        readonly RecipeSigns signs;
        readonly ProjectView projects;
        readonly RectTransform pickup, toggle, filters;
        readonly Text boosterTime;
        (int walk,int plant,int crew) lastBoost;
        readonly CityUpkeep upkeep;
        readonly Text coach;
        readonly RectTransform coachCard;
        string lesson;
        readonly Text album;
        readonly RectTransform projectButton;
        readonly Image filterMark;
        readonly RectTransform entranceSign;
        readonly Text entranceHint;
        readonly RectTransform[] contents = new RectTransform[Backpack.Kinds];
        readonly Text[] quantities = new Text[Backpack.Kinds];
        readonly Image strike;
        readonly Text requestLabel;
        readonly HudIconMotion rewardMotion, requestMotion, shopMotion, teamMotion;
        readonly RectTransform rewardsButton;

        void UpdateRewards(long now)
        {
            bool show=park.Open && !delivery.Driving;
            if(rewardsButton.gameObject.activeSelf!=show) rewardsButton.gameObject.SetActive(show);
            if(!show) return;
            var state=yard.State.rewards;
            bool rank=yard.State.airportRestored && state.Ready(model.Config.rewards.Terms(state.rank));
            bool daily=state.DailyReady(model,now);
            rewardMotion.SetReady(ui,rank || daily);
            rewardsButton.anchoredPosition=new Vector2(54,projectButton.gameObject.activeSelf?-210:-124);
        }
        readonly RectTransform requestButton;
        int lastReward=-1, activeRequests, readyRequests;
        float requestPulse;

        float RequestY=>-124-(projectButton.gameObject.activeSelf?86:0)-(rewardsButton.gameObject.activeSelf?86:0);
        void AnimateRequests()
        {
            if(requestPulse<=0 || !requestButton.gameObject.activeInHierarchy) return;
            var plan=upkeep.Plan.requests;
            requestPulse=Mathf.Max(0,requestPulse-Time.unscaledDeltaTime/Mathf.Max(.1f,plan.attentionSeconds));
            float wave=Mathf.Sin(requestPulse*Mathf.PI*2);
            float bounce=wave*wave*Mathf.Sqrt(requestPulse);
            requestButton.localScale=Vector3.one*(1+plan.attentionScale*bounce);

            requestButton.anchoredPosition=new Vector2(54,RequestY+4*bounce);
        }

        void RefreshRequestButton()
        {
            bool unlocked=false;
            int reward=0, active=0, ready=0;
            var slots=upkeep.Requests.slots;
            for(int i=0;i<slots.Length;i++){
                var job=slots[i];
                if(job==null) continue;
                unlocked|=job.goal>0 || job.next>0;
                if(job.goal>0) active|=1<<i;
                if(job.Ready){ ready|=1<<i; reward+=job.reward; }
            }
            if((active & ~activeRequests)!=0 || (ready & ~readyRequests)!=0) requestPulse=1;
            activeRequests=active;
            readyRequests=ready;
            var button=requestButton.gameObject;
            if(button.activeSelf!=unlocked) button.SetActive(unlocked);
            if(requestPulse<=0) requestButton.anchoredPosition=new Vector2(54,RequestY);
            requestMotion.SetReady(ui,ready!=0);
            if(lastReward==reward) return;
            lastReward=reward;
            requestLabel.transform.parent.gameObject.SetActive(reward>0);
            requestLabel.color=HudFactory.Ink;
            requestLabel.text=text.Format("cash",reward);
        }
        long lastRequestSecond;
        void UpdateBoosts()
        {
            var b=model.Boosts;
            var seconds=(Mathf.CeilToInt(b.walk),Mathf.CeilToInt(b.plant),Mathf.CeilToInt(b.crew));
            if(seconds==lastBoost) return;
            lastBoost=seconds;
            string timers="";
            void Append(int value){
                if(value<=0) return;
                if(timers.Length>0) timers+="  ";
                timers+=$"{value/60}:{value%60:00}";
            }
            Append(lastBoost.walk);
            Append(lastBoost.plant);
            Append(lastBoost.crew);

            boosterTime.text=timers;
        }

        public void UpdateRequests()
        {
            menus.RefreshCatalog();
            UpdateBoosts();
            AnimateRequests();
            long now=CityUpkeep.Now;
            if(now==lastRequestSecond) return;
            lastRequestSecond=now;
            UpdateRewards(now);
            menus.UpdateRequests(now,upkeep.RefreshRequests(now));
            RefreshRequestButton();
        }

        public void UpdateDistricts()
        {
            int area = delivery.Driving ? (delivery.Position.z >= model.Config.passageEnd ? 3 : 4) :
                salvage.Inside ? -1 : yard.InIndustry ? 4 :
                trade.Inside ? 3 : yard.Inside ? 2 : park.Inside ? 1 : 0;
            if(!menus.IsOpen && delivery.State.unclaimedBackhaul>0){
                menus.BackhaulReward();
                return;
            }
            if(!menus.IsOpen && salvage.RewardPending){
                menus.SalvageReward();
                return;
            }
            cityPanel.Tick(area);
            if (!menus.IsOpen && upkeep.Work<=0 && salvage.TryAnnounce(out bool airport))
            {
                menus.EastRequirements(airport);
                return;
            }
            var order = delivery.State;
            if (menus.IsOpen || !delivery.Available || order.offered || order.completed > 0 || delivery.Driving) return;
            order.offered = true;
            menus.Order();
            model.ParkChanged();
        }
        readonly RectTransform shopButton, teamButton, orderButton;

        bool market, inside, inYard;
        int lastRemaining = -1;
        string instruction;
        Destination lastGoal;
        readonly SalvageSession salvage;
        readonly RectTransform salvageButton;
        readonly Text salvageLabel, freightStatus;
        int lastFreight=-1, lastFreightStage=-1;
        readonly HudProgressBar salvageProgress;
        bool exploring;
        string previousJob;
        int lastDone=-1, lastCash=-1;
        bool lastAirport;
        readonly GameText text;
        readonly ParkSession park;
        readonly DeliverySession delivery;
        readonly FactorySession factory;
        readonly MarketSession trade;
        readonly Playground yard;
        string hint;
        int screenWidth, screenHeight;
        public bool IsOpen { get { if (screenWidth != Screen.width || screenHeight != Screen.height) Resize(); return menus.IsOpen; } }
        public Vector2 JoystickCenter => joystick.gameObject.activeSelf ? joystick.position : new Vector3(-500, -500);
        public float JoystickRadius => model.Config.joystickRadius * canvas.scaleFactor;

        [VContainer.Inject]
        public ShiftHud(StoreService store,SalvageSession salvage, CityNavigation navigation, ProjectOpening opening, ProjectView projects, CityUpkeep upkeep, DeliverySession delivery, FactorySession factory, MarketSession trade, Playground yard, ParkSession park, GameText text, ShiftModel model, Camera camera, CityShift scene, HudFactory ui)
        {
            this.upkeep = upkeep;
            this.projects = projects;
            this.delivery = delivery;
            this.factory = factory;
            this.trade = trade;
            this.yard = yard;
            this.park = park;
            this.text = text;
            this.model = model;
            actor = scene.worker;
            this.ui = ui;
            this.camera = camera;
            canvas = new GameObject("City HUD", typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            root = ui.Rect(canvas.transform, "Safe area", HudFactory.Center, 0, 0, 0, 0);
            play = ui.Rect(root, "Shift", HudFactory.Center, 0, 0, 0, 0);
            play.anchorMin = Vector2.zero;
            play.anchorMax = Vector2.one;
            Resize();

            this.salvage=salvage;
            salvageButton=ui.Button(play,new Vector2(.5f,0),0,147,372,76,() =>
            {
                if (salvage.Price>0 && !salvage.Enabled) menus.EastRequirements(salvage.Inside);
                else if(salvage.CanRestore) menus.Collection(salvage.Section/4);
                else salvage.Act();
            });
            salvageLabel=ui.Label(salvageButton,"",0,0,350,68,22);
            salvageProgress=new HudProgressBar(ui,salvageButton,0,-22,310);
            salvageProgress.Track.gameObject.SetActive(false);
            salvageButton.gameObject.SetActive(false);
            freightStatus=ui.Label(ui.Icon(play,Glyph.Plate,0,-183,340,54,HudFactory.Top).transform,"",0,0,320,44,20);
            freightStatus.color=HudFactory.Ochre;
            freightStatus.transform.parent.gameObject.SetActive(false);
            entranceSign = ui.Icon(play,Glyph.Plate,0,0,246,70,Vector2.zero).rectTransform;
            entranceHint = ui.Label(entranceSign,text["yard.unlock"],0,0,226,60,21);
            entranceHint.color = HudFactory.Ochre;
            entranceSign.gameObject.SetActive(false);
            signs = new RecipeSigns(ui,play,text,navigation,model.Config,delivery,OpenOrder);
            var money=ui.Icon(play,Glyph.Navy,137,-43,256,64,Vector2.up).rectTransform;
            money.name="Balance";
            money.GetComponent<Image>().color=HudFactory.Glass;
            ui.Icon(money,Glyph.Coin,-94,0,50,50);
            wallet=ui.Label(money,"",-4,1,132,54,34);
            var mission=ui.Button(play,HudFactory.Top,0,-37,438,53,OpenObjective,Glyph.Paper);
            ui.Sticker(mission,Glyph.DumpTruck,-194,2,55);
            ui.Label(mission,"·",-10,1,19,42,28);
            quest=ui.Label(mission,"",-90,1,146,48,23);
            quest.resizeTextMinSize=13;
            var objective=ui.Rect(mission,"Objective",HudFactory.Center,100,0,233,49);
            orderButton=ui.Button(objective,HudFactory.Center,0,0,233,49,OpenOrder,Glyph.Work);
            orderButton.name="ObjectiveOrder";
            orderButton.gameObject.SetActive(false);
            bottleHint=ui.Icon(objective,Glyph.Bottle,-96,1,26,28);
            cargoHint=ui.Icon(objective,Glyph.Pack,-96,1,26,28);
            cargoHint.enabled=false;
            task=ui.Label(objective,"",14,1,197,48,22);
            task.resizeTextMinSize=14;
            var status=ui.Icon(play,Glyph.Navy,-116,-112,213,40,Vector2.one).rectTransform;
            status.GetComponent<Image>().color=HudFactory.Glass;
            district=ui.Label(status,"",-29,0,141,39,19);
            progress=ui.Label(status,"",71,0,60,37,19);

            coachCard = ui.Icon(play, Glyph.Plate, 0, -180, 340, 62, HudFactory.Top).rectTransform;
            coach = ui.Label(coachCard, "", 0, 0, 318, 54, 19);
            coach.color = HudFactory.Ochre;
            coachCard.gameObject.SetActive(false);
            joystick = ui.Icon(play, Glyph.Circle, 97, 96, 154, 154, Vector2.zero).rectTransform;
            joystick.GetComponent<Image>().color = new Color(1, 1, 1, .66f);
            ui.Icon(joystick, Glyph.Circle, 0, 0, 145, 145).color = new Color(.12f, .19f, .36f, .48f);
            for (int i = 0; i < 4; i++)
            {
                var rotation = Quaternion.Euler(0, 0, i * 90);
                var offset = rotation * Vector3.up * 58;
                ui.Icon(joystick, Glyph.Tip, offset.x, offset.y, 24, 24).transform.localRotation = rotation;
            }
            knob = ui.Icon(joystick, Glyph.Stick, 0, 0, 70, 70).rectTransform;
            bag = ui.Icon(play, Glyph.Navy, 0, 0, 124, 46, Vector2.zero).rectTransform;
            bag.GetComponent<Image>().color=HudFactory.Glass;
            ui.Icon(bag,Glyph.Pack,-38,2,35,35);
            load = ui.Label(bag, "", 19, 1, 76, 37, 23);

            arrow = ui.Icon(play, Glyph.Arrow, 0, 0, 45, 45, Vector2.zero).rectTransform;
            menus = new HudMenus(store,navigation,ui, root, play, camera, model, joystick, text, yard, factory, delivery, upkeep, projects, opening,salvage);
            AddButton(Glyph.Plus,Vector2.up,231,-43,57,57,"",menus.Store);
            projectButton=AddButton(Glyph.Helmet,Vector2.up,54,-124,76,75,"",menus.Projects);
            rewardsButton=AddButton(Glyph.Gift,Vector2.up,54,-210,76,75,"",menus.Rewards);
            rewardMotion=rewardsButton.GetComponent<HudIconMotion>();
            rewardsButton.gameObject.SetActive(false);
            var collection=AddButton(Glyph.Truck,Vector2.up,54,-389,80,78,"",()=>menus.Collection(-1));
            album=ui.Label(collection,"",0,-31,100,32,17);
            HudFactory.Floating(album);
            collection.gameObject.SetActive(false);
            cityPanel=new CityPanel(ui,play,text,model,upkeep,menus,camera);
            AddButton(Glyph.Map,Vector2.one,-142,-44,76,76,"",menus.Map);
            requestButton=ui.Button(play,Vector2.up,54,-284,78,78,menus.Requests,Glyph.Navy);
            requestButton.name="Resident requests";
            requestButton.GetComponent<Image>().color=HudFactory.Glass;
            requestMotion=HudIconMotion.Attach(ui.Icon(requestButton,Glyph.Checklist,0,3,56,56));
            var amount=ui.Icon(requestButton,Glyph.Paper,0,-23,76,29);
            requestLabel=ui.Label(amount.transform,"",0,0,70,28,20);
            requestButton.gameObject.SetActive(false);
            AddButton(Glyph.Gear, Vector2.one, -56, -44, 78, 76, "", menus.Settings);
            shopButton = AddButton(Glyph.Shop, Vector2.right, -185, 65, 120, 110, text["shop"], menus.Shop);
            teamButton = AddButton(Glyph.Team, Vector2.right, -64, 65, 116, 110, text["team"], menus.Team);
            shopMotion=shopButton.GetComponent<HudIconMotion>();
            teamMotion=teamButton.GetComponent<HudIconMotion>();
            pickup=ui.Icon(play,Glyph.Navy,-364,47,204,66,Vector2.right).rectTransform;
            pickup.GetComponent<Image>().color=HudFactory.Glass;
            RectTransform Tool(float x,Glyph icon,UnityEngine.Events.UnityAction click){
                var hit=ui.Button(pickup,HudFactory.Center,x,0,64,64,click,Glyph.Paper,Sound.Toggle);
                hit.GetComponent<Image>().color=Color.clear;
                HudIconMotion.Attach(ui.Icon(hit,icon,0,0,45,45));
                return hit;
            }
            toggle=Tool(-68,Glyph.Magnet,()=>model.TogglePickup(PickupBlock.Paused));
            strike=ui.Icon(toggle,Glyph.Coral,0,0,7,56);
            strike.transform.localRotation=Quaternion.Euler(0,0,45);
            var boosters=Tool(0,Glyph.Bolt,menus.Boosters);
            boosters.name="Boosters";
            boosterTime=ui.Label(boosters,"",0,40,165,24,16);
            HudFactory.Floating(boosterTime);
            filters=Tool(68,Glyph.Filter,menus.PickupFilters);
            filterMark=ui.Icon(filters,Glyph.Coral,20,20,16,16);
            inventory=ui.Icon(pickup,Glyph.Navy,-114,0,218,47).rectTransform;
            inventory.GetComponent<Image>().color=HudFactory.Glass;
            inventory.pivot=new Vector2(1,0);
            inventory.anchoredPosition=new Vector2(-114,0);
            for (int i=0;i<contents.Length;i++)
            {
                var entry = contents[i] = ui.Rect(inventory,"Cargo",Vector2.right,0,0,70,42);
                ui.Item(entry,(Cargo)i,-15,0,32);
                quantities[i] = ui.Label(entry,"",15,0,32,34,21);
                entry.gameObject.SetActive(false);
            }
            FitHud();
            text.Changed += Translate;
        }

        RectTransform AddButton(Glyph icon, Vector2 anchor, int x, int y, int w, int h, string title, UnityEngine.Events.UnityAction action)
        {
            bool large = title.Length > 0;
            var button=ui.Button(play,anchor,x,y,w,h,action,Glyph.Navy);
            button.GetComponent<Image>().color=icon==Glyph.Plus?Color.clear:HudFactory.Glass;
            float size=large?66:Mathf.Min(w,h)*.74f;
            HudIconMotion.Attach(ui.Icon(button,icon,0,large?15:0,size,size));
            if(large) ui.Label(button,title,0,-32,112,36,22);
            return button;
        }

        void FitHud()
        {
            float width=Screen.safeArea.width/canvas.scaleFactor;
            float shift=Mathf.Max(0,492-width/2);
            quest.transform.parent.GetComponent<RectTransform>().anchoredPosition=new Vector2(shift,-37);
            pickup.localScale=Vector3.one*Mathf.Clamp((width-230f)/745f,.9f,1f);
        }

        void Translate()
        {
            if (lesson != null) coach.text = text[lesson];
            entranceHint.text = text["yard.unlock"];
            lastFreight=-1;
            signs.Translate();

            lastReward=-1;

            shopButton.GetComponentInChildren<Text>(true).text = text["shop"];
            teamButton.GetComponentInChildren<Text>(true).text = text["team"];
            Refresh();
        }

        void Resize()
        {
            var area = Screen.safeArea;
            screenWidth = Screen.width;
            screenHeight = Screen.height;
            canvas.scaleFactor = Mathf.Min(area.width / 950f, Mathf.Max(area.width / 1280f, area.height / 720f));
            root.anchorMin = new Vector2(area.xMin / screenWidth, area.yMin / screenHeight);
            root.anchorMax = new Vector2(area.xMax / screenWidth, area.yMax / screenHeight);
            if(quest) FitHud();
        }

        RectTransform finale;
        Text caption;

        public void BeginTour(string key, UnityEngine.Events.UnityAction skip)
        {
            play.gameObject.SetActive(false);
            finale = ui.Rect(root,"Finale",HudFactory.Center,0,0,0,0);
            finale.anchorMin = Vector2.zero;
            finale.anchorMax = Vector2.one;
            var ribbon = ui.Icon(finale,Glyph.Plate,0,-64,560,76,HudFactory.Top);
            caption = ui.Label(ribbon.transform,text[key],0,0,525,66,30);
            var button = ui.Button(finale,Vector2.right,-125,56,210,64,skip);
            ui.Label(button,text["end.skip"],0,0,195,50,23);
        }

        public void Caption(string key) => caption.text = text[key];

        public void ShowResults(int cleaned, UnityEngine.Events.UnityAction resume)
        {
            EndTour();
            play.gameObject.SetActive(false);
            finale = ui.Rect(root,"Shift results",HudFactory.Center,0,0,0,0);
            finale.anchorMin = Vector2.zero;
            finale.anchorMax = Vector2.one;
            var shade = finale.gameObject.AddComponent<Image>();
            shade.color = new Color(.02f,.05f,.14f,.42f);
            var card = ui.Icon(finale,Glyph.Plate,0,0,620,440).transform;
            ui.Frame((RectTransform)card,129,82);
            ui.Icon(card,Glyph.Checklist,0,218,95,95);
            ui.Label(card,text["end.title"],0,129,410,65,36).color=Color.white;
            var line = ui.Label(card,text.Format("end.cleaned",cleaned),0,66,570,47,28);
            line.color = HudFactory.Pine;
            ui.Label(card,text.Format("end.goods",factory.State.made,delivery.State.completed),0,13,562,48,25);
            string time = model.FullTimer ? text.Format("end.time",(int)model.Elapsed/60,(int)model.Elapsed%60)
                : text["end.legacy"];
            ui.Label(card,time,0,-39,550,46,25);
            var next = ui.Button(card,HudFactory.Center,0,-138,455,86,resume);
            ui.Label(next,text["end.play"],0,0,440,74,31);
        }

        public void EndTour()
        {
            finale.gameObject.SetActive(false);
            Object.Destroy(finale.gameObject);
            play.gameObject.SetActive(true);
        }

        public void TogglePause()
        {
            if(delivery.State.unclaimedBackhaul>0 || salvage.RewardPending) return;
            if (IsOpen) menus.Close(); else menus.Settings();
        }

        bool ShowEastGoal => delivery.Available && !delivery.Loading && !delivery.Driving &&
            !yard.State.airportOpen && (yard.State.salvageOpen || delivery.State.completed>0);

        void OpenOrder()
        {
            if (delivery.CanOrder && !menus.IsOpen) menus.Order();
        }

        void OpenObjective()
        {
            if (delivery.Driving) return;
            if (ShowEastGoal && !salvage.AtAirport) menus.EastRequirements(yard.State.salvageOpen);
            else if (salvage.Inside) menus.Map();
            else if ((yard.Repairing || yard.CleanupNeeded) && !trade.Open) menus.CarouselObjective();
            else if (delivery.Available) menus.Order();
            else if (factory.Open && factory.Sorting && !factory.Hired ||
                yard.Active && !factory.Open && yard.Built && !yard.Hired ||
                model.Next==Upgrade.Assistant) menus.Team();
            else if (park.Open && !park.Running) menus.ParkObjective(park,quest.text);
            else menus.Shop();
        }

        void CheckPurchase()
        {
            var next=menus.Offers.Next();
            bool ready=next.HasValue && next.Value.Open && model.Cash>=next.Value.Due;
            shopMotion.SetReady(ui,ready && !next.Value.Team);
            teamMotion.SetReady(ui,ready && next.Value.Team);
        }

        public void Refresh()
        {
            RefreshRequestButton();
            UpdateRewards(CityUpkeep.Now);
            salvage.Refresh();
            previousJob=null;
            projects.Refresh();
            int owned=0;
            for(int i=0;i<3;i++) if(salvage.Collected(i)) owned++;
            album.text=text.Format("cars.count",owned);
            projectButton.gameObject.SetActive(delivery.State.completed>0 && !delivery.Driving);
            pickup.gameObject.SetActive(!delivery.Driving);
            strike.enabled = !model.AutoPickup;
            filterMark.enabled=(model.Blocked & PickupBlock.Materials)!=0;
            int index = 0;
            for (int i=0;i<contents.Length;i++)
            {
                int count = model.Amount((Cargo)i);
                bool show = count > 0 && (model.Mixed || model.BoxesPerSlot > 1 && i == (int)Cargo.Cardboard);
                var item = contents[i];
                if (show != item.gameObject.activeSelf) item.gameObject.SetActive(show);
                if (!show) continue;
                item.anchoredPosition = new Vector2(-37-72*(index%3),24+44*(index/3));
                quantities[i].text = count.ToString();
                index++;
            }

            inventory.gameObject.SetActive(index>0);
            inventory.sizeDelta=new Vector2(72*Mathf.Min(3,index)+8,48+44*Mathf.Max(0,(index-1)/3));
            inventory.anchoredPosition=new Vector2(-114,-24);
            shopButton.gameObject.SetActive(!delivery.Driving);
            teamButton.gameObject.SetActive(!delivery.Driving);
            CheckPurchase();
            wallet.text = text.Format("cash", model.Cash);
            load.text = text.Format("load", model.VisibleLoad, model.Slots);
            load.color = model.VisibleLoad >= model.Slots ? new Color32(255,218,93,255) : Color.white;
            RefreshDistrict();
            var quests = model.Config.district.quests;
            if (delivery.State.phase == Trip.Returning)
                quest.text = text.Format("trip.paid",delivery.Value);
            else if (delivery.Driving || delivery.Loading)
                quest.text = (text.Russian?"Кузов ":"Load ")+delivery.State.loaded+"/"+delivery.Required;
            else if (ShowEastGoal && salvage.CanUnlock(yard.State.salvageOpen))
                quest.text=text[yard.State.salvageOpen ? "east.readyAir" : "east.readyYard"];
            else if (ShowEastGoal)
            {
                var plan=model.Config.salvage;
                bool airport=yard.State.salvageOpen;
                int required=airport ? plan.requiredCars : plan.trips;
                int done=airport ? yard.State.vehicles : delivery.State.completed;
                quest.text=text.Format(airport ? "east.air" : "east.yard",Mathf.Min(done,required),required);
            }
            else if (delivery.Available)
                quest.text = text.Format("order.invite",delivery.Value);
            else if (factory.Open)
                quest.text = text.Format(factory.Goal, factory.State.made, model.Config.factory.crateGoal);
            else if (trade.Open)
                quest.text = trade.Clear ? text["trade.done"] : text.Format("trade.goal", trade.Clean, trade.Total);
            else if (yard.Active)
                quest.text = yard.CleanupNeeded ? text.Format("yard.boxesLeft",yard.BoxesLeft) :
                    text.Format(yard.Goal, yard.State.installed, model.Config.playground.seats);
            else if (park.Open)
                quest.text = park.Running ? text["park.ready"] : park.Clean == park.Total ? text[park.Objective] : text.Format(park.Objective, park.Done, park.Goal);
            else if (model.Completed == quests.Length)
                quest.text = text.Format("goal.done", Mathf.FloorToInt(model.Elapsed / 60), (int)model.Elapsed % 60);
            else
            {
                var current = quests[model.Completed];
                quest.text = current.goal switch
                {
                    DistrictPlan.Goal.Sales => text.Format(current.key, model.Sold, current.target),
                    DistrictPlan.Goal.Cleanup => text.Format(current.key, model.Cleaned, model.Total),
                    _ when model.Paid > 0 => text.Format("goal.paid", text[current.key], model.Paid, model.Price(model.Next)),
                    _ => text[current.key]
                };
            }
            instruction = model.Next switch
            {
                Upgrade.Backpack => text["task.bag"],
                Upgrade.Crusher => text["task.crusher"],
                Upgrade.Assistant => text["task.assistant"],
                Upgrade.Conveyor => text["task.conveyor"],
                Upgrade.Park => text["task.park"],
                _ => text["task.market"]
            };
            if (model.Next != Upgrade.Complete) instruction = text.Format("price", instruction, model.Remaining);
            ShowTask(lastGoal);
        }

        void RefreshDistrict()
        {
            district.transform.parent.gameObject.SetActive(!delivery.Loading);
            if (delivery.Driving || delivery.Loading)
            {
                district.text = text[delivery.Driving ? delivery.Hint :
                    delivery.Ready ? "freight.full" : "freight.title"];
                DrawProgress(delivery.Progress);

                return;
            }
            if (factory.Open && !market && !yard.Inside)
            {
                district.text = text["works.name"];
                float done = Mathf.Clamp01((float)factory.State.made / model.Config.factory.crateGoal);
                DrawProgress(done);
                return;
            }
            district.text = yard.Active && !market ? text["yard.name"] : market ? text["market"] : park.Open ? text["park.name"] : text["district"];
            float fraction = market ? (float)trade.Clean / trade.Total : yard.Active ? (float)yard.State.Clean / yard.Total : park.Open ? (float)park.Clean / park.Total : (float)model.Cleaned / model.Total;
            DrawProgress(fraction);
        }

        void DrawProgress(float fraction)
        {

            progress.text = text.Format("percent", Mathf.FloorToInt(fraction * 100));
        }

        void ShowTask(Destination goal)
        {
            lastRemaining = -1;
            lastGoal = goal;
            inside = park.Inside;
            bag.gameObject.SetActive(!delivery.Driving && (model.Count > 0 || !park.Open && goal is not (Destination.Wait or Destination.Pickup)));
            task.text = delivery.Driving ? text[delivery.State.phase == Trip.Unloading ? delivery.Hint : "trip.controls"] :
                market && !trade.Open ? text["task.return"] :
                hint=="trip.board" ? (text.Russian?"К машине <color=#00AC82>→</color>":"To truck <color=#00AC82>→</color>") :
                hint == "works.insert" || hint == "works.wait" ? text.Format(hint, factory.State.blocks, model.Config.factory.blocksPerCrate) :
                hint == "works.pick" ? text.Format(hint, factory.State.sorted) :
                hint != null ? text[hint] :
                model.Ready && (model.Next != Upgrade.Park || model.Count == 0) ? instruction :
                model.Glass ? text.Format("park.sell", model.Config.park.glassPrice) :
                park.Open && goal == Destination.Gather ? text[park.Running ? park.Inside ? "park.glass" : "task.market" : park.Clean == park.Total ? "park.valve" : park.Vacuum ? "park.suck" : "park.walk"] :
                goal == Destination.Sell && model.Next == Upgrade.Backpack ? text["learn.sell"] :
                goal == Destination.Sell ? (model.CarryingProduct ? text.Format("task.product", model.Line.Recipe.unitPrice) : text.Format("task.bottles", model.Config.salePrice)) :
                goal == Destination.Load ? text.Format("task.load", model.Line.Input, model.Line.Recipe.inputCapacity) :
                goal == Destination.Wait ? text.Format("task.wait", model.Line.Input) :
                goal == Destination.Pickup ? text.Format("task.take", model.Line.Output) :
                model.Line.Output == model.Line.Capacity ? text["task.full"] :
                model.Next == Upgrade.Conveyor && !model.Unlocked ? text["task.clean"] :
                model.Cleaned == 0 ? text["learn.move"] :
                model.Next == Upgrade.Backpack ? text.Format("learn.collect",model.Count,model.Capacity) :
                text["task.gather"];
        }

        public void Track(Vector2 stick, Vector3 target, Destination goal, string prompt)
        {

            if (!delivery.Driving && stick != Vector2.zero) model.Tutorial.Complete(Lessons.Movement);
            if (yard.State.installed > 0) model.Tutorial.Complete(Lessons.Press);
            var key = cityPanel.AlertVisible || (salvage.AtAirport && salvage.Freight.Pending) ? null : model.Tutorial.Hint(model,goal,prompt,delivery.State,delivery.Ready,upkeep.Open);
            if (key != lesson)
            {
                lesson = key;
                coachCard.gameObject.SetActive(key != null);
                if (key != null) coach.text = text[key];
            }
            bool buying = key is "coach.pack" or "coach.build" or "coach.accept";
            var fx = model.Config.feedback;
            if (!menus.IsOpen) model.Tutorial.AdvancePickup(key,Time.deltaTime,model.Config.pickupLessonSeconds);
            bool resume = model.Tutorial.Enabled && prompt == "pickup.resume";
            bool needFilter = model.Tutorial.Enabled && prompt is "pickup.needProducts" or "pickup.needPlastic" or "pickup.needBox" or "pickup.needGlass";
            float pulse = fx.pulse * Mathf.Abs(Mathf.Sin(Time.time * fx.arrowFrequency));
            shopButton.localScale=Vector3.one*(buying?1+pulse:1);
            toggle.localScale = Vector3.one * (resume || key == "coach.magnet" ? 1 + pulse : 1);
            filters.localScale = Vector3.one * (needFilter || key == "coach.filter" ? 1 + pulse : 1);
            knob.anchoredPosition = stick * model.Config.stickTravel;
            salvage.Guide();
            bool showAlbum=salvage.Inside && !salvage.AtAirport && yard.State.salvageOpen && !delivery.Driving;
            if(album.transform.parent.gameObject.activeSelf!=showAlbum) album.transform.parent.gameObject.SetActive(showAlbum);
            var freight=salvage.Freight;
            var freightCard=freightStatus.transform.parent.gameObject;
            bool transporting=salvage.AtAirport && freight.Pending;
            if(freightCard.activeSelf!=transporting) freightCard.SetActive(transporting);
            if(transporting){
                int stage=freight.Time<freight.Outbound ? 0 : 1;
                if(lastFreight!=freight.Section || lastFreightStage!=stage){
                    lastFreight=freight.Section;
                    lastFreightStage=stage;
                    freightStatus.text=text[stage==0?"air.collect":"air.transit"];
                }
            }
            bool routing=upkeep.Target>=0 || prompt is "scrap.airport" or "scrap.yard" ||
                prompt?.StartsWith("nav.",System.StringComparison.Ordinal)==true;
            bool active=!delivery.Driving && salvage.Hint!=null && (!routing || salvage.Price>0 || salvage.Busy);
            if (routing && salvage.Inside && !active)
            {
                var plan=model.Config.salvage;
                if(actor.position.x<plan.salvageCenter.x-plan.salvageHalf.x && prompt is ("scrap.yard" or "scrap.airport"))
                    target=plan.Yard(-plan.salvageHalf.x+plan.passage,0);
                else if(actor.position.z<plan.YardEdge && prompt!="scrap.airport") target=plan.YardDoor;
                else if(prompt=="scrap.airport") target=plan.AirDoor;
                else target=plan.Entry-Vector3.right*plan.passage;
            }
            bool changed = market != trade.Inside || exploring!=active;
            if (active)
            {
                target=salvage.Target;
                prompt=salvage.Hint;
            }
            if (exploring && !active) Refresh();
            exploring=active;
            bool action=active && salvage.InReach && prompt is not ("scrap.done" or "scrap.tow" or "air.wait");
            if(salvageProgress.Track.gameObject.activeSelf!=salvage.Busy){
                salvageProgress.Track.gameObject.SetActive(salvage.Busy);
                salvageButton.GetComponent<Button>().interactable=!salvage.Busy;
                salvageLabel.rectTransform.anchoredPosition=salvage.Busy ? Vector2.up*12 : Vector2.zero;
            }
            if(salvage.Busy) salvageProgress.Set(salvage.Progress);
            if (salvageButton.gameObject.activeSelf!=action) salvageButton.gameObject.SetActive(action);
            if (changed || inYard != yard.Inside) { market = trade.Inside; inYard = yard.Inside; RefreshDistrict(); }
            bool newHint = hint != prompt;
            hint = prompt;
            bool offer = delivery.CanOrder && (hint is "trip.accept" or "trade.accept");
            if (orderButton.gameObject.activeSelf != offer) orderButton.gameObject.SetActive(offer);
            cargoHint.enabled = prompt != "trip.board" && prompt != null && (prompt.StartsWith("nav.", System.StringComparison.Ordinal) || prompt.StartsWith("yard.", System.StringComparison.Ordinal) || prompt.StartsWith("trade.", System.StringComparison.Ordinal) || prompt.StartsWith("works.", System.StringComparison.Ordinal) || prompt.StartsWith("trip.", System.StringComparison.Ordinal)) && prompt != "yard.plastic";
            bottleHint.enabled = !cargoHint.enabled && prompt!="trip.board";
            if (newHint || changed || goal != lastGoal || park.Running && inside != park.Inside) ShowTask(goal);

            if(active && (previousJob!=prompt || changed || newHint || lastDone!=salvage.Done ||
                lastCash!=model.Cash || lastAirport!=salvage.AtAirport))
            {
                previousJob=prompt;
                lastDone=salvage.Done;
                lastCash=model.Cash;
                lastAirport=salvage.AtAirport;
                district.text=text[lastAirport?"scrap.airport":"scrap.yard"];
                DrawProgress(Mathf.Clamp01((float)lastDone/salvage.Required));
                task.text=prompt=="air.offer" ? text.Format(prompt,salvage.FlightReward) : text[prompt];
                cargoHint.enabled=true;
                bottleHint.enabled=false;
                salvageLabel.text=salvage.Price<=0 ? task.text :
                    salvage.Done<salvage.Required ? text.Format(salvage.Inside ? "east.needCars" : "east.needTrips",salvage.Required-salvage.Done) :
                    model.Cash<salvage.Price ? text.Format("east.missing",salvage.Price-model.Cash) : text.Format("scrap.buy",salvage.Price);
                salvageLabel.color=salvage.Price>0 && !salvage.Enabled ? Color.gray : Color.white;
                quest.text=text.Format(salvage.Price>0 && !salvage.Inside ? "east.yard" :
                    lastAirport ? "scrap.parts" : yard.State.airportOpen ? "scrap.cars" : "east.air",
                    Mathf.Min(lastDone,salvage.Required),salvage.Required);
            }
            if (active)
            {
                bottleHint.enabled=false;
                cargoHint.enabled=true;
            }
            Vector2 Local(Vector3 world) => ((Vector2)camera.WorldToScreenPoint(world) - Screen.safeArea.min) / canvas.scaleFactor;
            var worldFeet=delivery.Driving ? delivery.Position : actor.position;
            Vector2 feet = Local(worldFeet);
            bag.anchoredPosition = feet + Vector2.up * (model.Config.bagOffset + Mathf.Max(0, model.VisibleLoad - model.Config.visibleStackBase) * model.Config.bagRisePerItem);
            var bounds = play.rect;
            var origin = feet + bounds.min;
            float radius = bag.gameObject.activeSelf ? bag.rect.width / 2 : bag.rect.height;
            float head = bag.gameObject.activeSelf ? bag.anchoredPosition.y - feet.y + bag.rect.height / 2 : model.Config.bagOffset;
            var player = Rect.MinMaxRect(origin.x-radius-10,origin.y-12,origin.x+radius+10,origin.y+head+10);
            PlayerBounds = player;
            float top = bounds.yMax - (cityPanel.AlertVisible ? 125 : key == null ? 80 : 215);
            cityPanel.Track(player,bounds,top,origin,delivery.Driving,worldFeet);
            var context = upkeep.Work>0 ? cityPanel.RepairPanel : ContextPanel;
            bool detail = signs.Track(camera,play,delivery.Driving,player,top,context,upkeep.Work>0 || salvage.Busy,bag);
            cityPanel.AvoidDetail(signs.Detail,play);
            string gateKey = yard.GateHint(out var gatePoint);
            bool showEntrance = !delivery.Driving && gateKey != null && !detail && !ActionBusy && !context;
            if (entranceSign.gameObject.activeSelf != showEntrance) entranceSign.gameObject.SetActive(showEntrance);
            if (showEntrance)
            {
                entranceHint.text = text[gateKey];
                var point = Local(gatePoint + Vector3.up * model.Config.playground.signHeight);
                // Keep the banner on the far side of the barrier, clear of the backpack.
                point.x -= (entranceSign.rect.width + bag.rect.width) * .5f;
                point.x = Mathf.Max(point.x,entranceSign.rect.width/2);
                point.y = Mathf.Clamp(point.y,entranceSign.rect.height/2,play.rect.height-195);
                entranceSign.anchoredPosition = RecipeSigns.AvoidPlayer(point + bounds.min,
                    entranceSign.rect.size, player, bounds, top) - bounds.min;
            }
            if (upkeep.Work>0 || offer || delivery.CanBoard && hint == "trip.board")
            {
                arrow.gameObject.SetActive(false);
                return;
            }
            bool guidingRoute = hint?.StartsWith("nav.",System.StringComparison.Ordinal)==true || hint is "trade.toTown" or "trade.toYard" or "trade.toMarket";
            if (!guidingRoute && model.Ready && model.Next != Upgrade.Park)
            {
                var button = model.Next == Upgrade.Assistant ? teamButton : shopButton;
                arrow.gameObject.SetActive(true);
                arrow.position = button.position + Vector3.up * (button.rect.height / 2 + 20) * canvas.scaleFactor;
                arrow.localRotation = Quaternion.Euler(0, 0, 180);
                return;
            }
            if (market && hint == "trade.collect")
            {
                if (lastRemaining != trade.Total - trade.Clean || newHint || changed)
                {
                    lastRemaining = trade.Total - trade.Clean;
                    task.text = text.Format("trade.remaining",lastRemaining);
                }
            }
            if (market && !trade.Open) target = new Vector3(0, 0, model.Config.passageStart);
            var delta = Local(target) - feet;
            bool pinpoint=guidingRoute || hint=="yard.collect" || hint=="yard.fit";
            bool show = delta.magnitude > (pinpoint ? arrow.rect.width*.5f : model.Config.arrowThreshold);
            if (arrow.gameObject.activeSelf != show) arrow.gameObject.SetActive(show);
            if (!show) return;
            var feedback = model.Config.feedback;
            float bounce = feedback.arrowBounce * Mathf.Sin(Time.time * feedback.arrowFrequency);
            var pos = Local(target) + Vector2.up * (delivery.Driving || guidingRoute ? 0 : 38 + bounce);
            var size = Screen.safeArea.size / canvas.scaleFactor;
            pos.x = Mathf.Clamp(pos.x, 28, size.x - 28);
            pos.y = Mathf.Clamp(pos.y, 35, size.y - 168);
            arrow.anchoredPosition = pos;
            arrow.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, delta));
        }

        public void Dispose()
        {
            cityPanel.Dispose();
            text.Changed -= Translate;
            menus.Close();
            if (canvas) Object.Destroy(canvas.gameObject);
        }
    }
}
