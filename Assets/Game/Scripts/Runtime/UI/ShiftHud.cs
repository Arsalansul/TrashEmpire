using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class ShiftHud : System.IDisposable
    {
        public Transform Play => play;

        // Same rect and pivot as Play so screen-to-HUD positions stay valid.
        // Keep input controls on the original raycast canvas.
        internal void GroupAnimatedFeedback(RectTransform coin, RectTransform notice)
        {
            var layer = new GameObject("Animated HUD", typeof(RectTransform), typeof(Canvas))
                .GetComponent<RectTransform>();
            layer.SetParent(play, false);
            layer.SetSiblingIndex(bag.GetSiblingIndex());
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.pivot = play.pivot;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            Money.SetParent(layer, false);
            bag.SetParent(layer, false);
            arrow.SetParent(layer, false);
            coin.SetParent(layer, false);
            notice.SetParent(layer, false);
        }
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
        readonly Vector2 rewardsHome, requestHome, missionHome;

        void UpdateRewards(long now)
        {
            bool show=park.Open && !delivery.Driving;
            if(rewardsButton.gameObject.activeSelf!=show) rewardsButton.gameObject.SetActive(show);
            if(!show) return;
            var state=yard.State.rewards;
            bool rank=yard.State.airportRestored && state.Ready(model.Config.rewards.Terms(state.rank));
            bool daily=state.DailyReady(model,now);
            rewardMotion.SetReady(ui,rank || daily);
            rewardsButton.anchoredPosition=projectButton.gameObject.activeSelf ? rewardsHome : projectButton.anchoredPosition;
        }
        readonly RectTransform requestButton;
        int lastReward=-1, activeRequests, readyRequests;
        float requestPulse;

        float RequestY => !rewardsButton.gameObject.activeSelf ? rewardsButton.anchoredPosition.y :
            projectButton.gameObject.activeSelf ? requestHome.y : rewardsHome.y;
        void AnimateRequests()
        {
            if(requestPulse<=0 || !requestButton.gameObject.activeInHierarchy) return;
            var plan=upkeep.Plan.requests;
            requestPulse=Mathf.Max(0,requestPulse-Time.unscaledDeltaTime/Mathf.Max(.1f,plan.attentionSeconds));
            float wave=Mathf.Sin(requestPulse*Mathf.PI*2);
            float bounce=wave*wave*Mathf.Sqrt(requestPulse);
            requestButton.localScale=Vector3.one*(1+plan.attentionScale*bounce);

            requestButton.anchoredPosition=new Vector2(requestHome.x,RequestY+4*bounce);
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
            if(requestPulse<=0) requestButton.anchoredPosition=new Vector2(requestHome.x,RequestY);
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
            long now=upkeep.Now;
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
            canvas = ui.CanvasRoot();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            root = ui.Rect(canvas.transform, UiId.ShiftHud_Root);
            play = ui.Rect(root, UiId.ShiftHud_Play);
            play.anchorMin = Vector2.zero;
            play.anchorMax = Vector2.one;
            Resize();

            this.salvage=salvage;
            salvageButton=ui.Button(play, UiId.ShiftHud_SalvageButton, () =>
            {
                if (salvage.Price>0 && !salvage.Enabled) menus.EastRequirements(salvage.Inside);
                else if(salvage.CanRestore) menus.Collection(salvage.Section/4);
                else salvage.Act();
            });
            salvageLabel=ui.Label(salvageButton, UiId.ShiftHud_SalvageLabel, "");
            salvageProgress=new HudProgressBar(ui,salvageButton,0,-22,310);
            salvageProgress.Track.gameObject.SetActive(false);
            salvageButton.gameObject.SetActive(false);
            var freight=ui.Icon(play, UiId.ShiftHud_Freight).transform;
            freightStatus=ui.Label(freight, UiId.ShiftHud_FreightStatus, "");
            freightStatus.color=HudFactory.Ochre;
            freightStatus.transform.parent.gameObject.SetActive(false);
            entranceSign = ui.Icon(play, UiId.ShiftHud_EntranceSign).rectTransform;
            entranceHint = ui.Label(entranceSign, UiId.ShiftHud_EntranceHint, text["yard.unlock"]);
            entranceHint.color = HudFactory.Ochre;
            entranceSign.gameObject.SetActive(false);
            signs = new RecipeSigns(ui,play,text,navigation,model.Config,delivery,OpenOrder);
            var money=ui.Icon(play, UiId.ShiftHud_Money).rectTransform;
            money.name="Balance";
            money.GetComponent<Image>().color=HudFactory.Glass;
            ui.Icon(money, UiId.ShiftHud_Coin);
            wallet=ui.Label(money, UiId.ShiftHud_Wallet, "");
            var mission=ui.Button(play, UiId.ShiftHud_Mission, OpenObjective);
            ui.Icon(mission, UiId.ShiftHud_DumpTruck);
            ui.Label(mission, UiId.ShiftHud_Label, "·");
            quest=ui.Label(mission, UiId.ShiftHud_Quest, "");
            quest.resizeTextMinSize=13;
            var objective=ui.Rect(mission, UiId.ShiftHud_Objective);
            orderButton=ui.Button(objective, UiId.ShiftHud_OrderButton, OpenOrder);
            orderButton.name="ObjectiveOrder";
            orderButton.gameObject.SetActive(false);
            bottleHint=ui.Icon(objective, UiId.ShiftHud_BottleHint);
            cargoHint=ui.Icon(objective, UiId.ShiftHud_CargoHint);
            cargoHint.enabled=false;
            task=ui.Label(objective, UiId.ShiftHud_Task, "");
            task.resizeTextMinSize=14;
            var status=ui.Icon(play, UiId.ShiftHud_Status).rectTransform;
            status.GetComponent<Image>().color=HudFactory.Glass;
            district=ui.Label(status, UiId.ShiftHud_District, "");
            progress=ui.Label(status, UiId.ShiftHud_Progress, "");

            coachCard = ui.Icon(play, UiId.ShiftHud_CoachCard).rectTransform;
            coach = ui.Label(coachCard, UiId.ShiftHud_Coach, "");
            coach.color = HudFactory.Ochre;
            coachCard.gameObject.SetActive(false);
            joystick = ui.Icon(play, UiId.ShiftHud_Joystick).rectTransform;
            joystick.GetComponent<Image>().color = new Color(1, 1, 1, .66f);
            ui.Icon(joystick, UiId.ShiftHud_Circle).color = new Color(.12f, .19f, .36f, .48f);
            for (int i = 0; i < 4; i++)
            {
                var rotation = Quaternion.Euler(0, 0, i * 90);
                var offset = rotation * Vector3.up * 58;
                ui.Icon(joystick, UiId.ShiftHud_Tip, x: offset.x, y: offset.y).transform.localRotation = rotation;
            }
            knob = ui.Icon(joystick, UiId.ShiftHud_Knob).rectTransform;
            bag = ui.Icon(play, UiId.ShiftHud_Bag).rectTransform;
            bag.GetComponent<Image>().color=HudFactory.Glass;
            ui.Icon(bag, UiId.ShiftHud_Pack);
            load = ui.Label(bag, UiId.ShiftHud_Load, "");

            arrow = ui.Icon(play, UiId.ShiftHud_Arrow).rectTransform;
            menus = new HudMenus(store,navigation,ui, root, play, camera, model, joystick, text, yard, factory, delivery, upkeep, projects, opening,salvage);
            var plusButton=ui.Button(play, UiId.ShiftHud_PlusButton, menus.Store);
            HudIconMotion.Attach(ui.Icon(plusButton, UiId.ShiftHud_Plus));
            projectButton=ui.Button(play, UiId.ShiftHud_ProjectButton, menus.Projects);
            HudIconMotion.Attach(ui.Icon(projectButton, UiId.ShiftHud_Helmet));
            rewardsButton=ui.Button(play, UiId.ShiftHud_RewardsButton, menus.Rewards);
            HudIconMotion.Attach(ui.Icon(rewardsButton, UiId.ShiftHud_Gift));
            rewardMotion=rewardsButton.GetComponent<HudIconMotion>();
            rewardsButton.gameObject.SetActive(false);
            var collection=ui.Button(play, UiId.ShiftHud_Collection, ()=>menus.Collection(-1));
            HudIconMotion.Attach(ui.Icon(collection, UiId.ShiftHud_Truck));
            album=ui.Label(collection, UiId.ShiftHud_Album, "");
            collection.gameObject.SetActive(false);
            cityPanel=new CityPanel(ui,play,text,model,upkeep,menus,camera);
            var mapButton=ui.Button(play, UiId.ShiftHud_MapButton, menus.Map);
            HudIconMotion.Attach(ui.Icon(mapButton, UiId.ShiftHud_Map));
            requestButton=ui.Button(play, UiId.ShiftHud_RequestButton, menus.Requests);
            rewardsHome=rewardsButton.anchoredPosition;
            requestHome=requestButton.anchoredPosition;
            missionHome=mission.anchoredPosition;
            requestButton.name="Resident requests";
            requestButton.GetComponent<Image>().color=HudFactory.Glass;
            requestMotion=HudIconMotion.Attach(ui.Icon(requestButton, UiId.ShiftHud_Checklist));
            var amount=ui.Icon(requestButton, UiId.ShiftHud_Amount);
            requestLabel=ui.Label(amount.transform, UiId.ShiftHud_RequestLabel, "");
            requestButton.gameObject.SetActive(false);
            var gearButton=ui.Button(play, UiId.ShiftHud_GearButton, menus.Settings);
            HudIconMotion.Attach(ui.Icon(gearButton, UiId.ShiftHud_Gear));
            shopButton=ui.Button(play, UiId.ShiftHud_ShopButton, menus.Shop);
            HudIconMotion.Attach(ui.Icon(shopButton, UiId.ShiftHud_Shop));
            ui.Label(shopButton, UiId.ShiftHud_Label2, text["shop"]);
            teamButton=ui.Button(play, UiId.ShiftHud_TeamButton, menus.Team);
            HudIconMotion.Attach(ui.Icon(teamButton, UiId.ShiftHud_Team));
            ui.Label(teamButton, UiId.ShiftHud_Label3, text["team"]);
            shopMotion=shopButton.GetComponent<HudIconMotion>();
            teamMotion=teamButton.GetComponent<HudIconMotion>();
            pickup=ui.Icon(play, UiId.ShiftHud_Pickup).rectTransform;
            pickup.GetComponent<Image>().color=HudFactory.Glass;
            toggle=ui.Button(pickup, UiId.ShiftHud_Toggle, ()=>model.TogglePickup(PickupBlock.Paused), sound: Sound.Toggle);
            HudIconMotion.Attach(ui.Icon(toggle, UiId.ShiftHud_Magnet));
            strike=ui.Icon(toggle, UiId.ShiftHud_Strike);
            strike.transform.localRotation=Quaternion.Euler(0,0,45);
            var boosters=ui.Button(pickup, UiId.ShiftHud_Boosters, menus.Boosters, sound: Sound.Toggle);
            HudIconMotion.Attach(ui.Icon(boosters, UiId.ShiftHud_Bolt));
            boosters.name="Boosters";
            boosterTime=ui.Label(boosters, UiId.ShiftHud_BoosterTime, "");
            filters=ui.Button(pickup, UiId.ShiftHud_Filters, menus.PickupFilters, sound: Sound.Toggle);
            HudIconMotion.Attach(ui.Icon(filters, UiId.ShiftHud_Filter));
            filterMark=ui.Icon(filters, UiId.ShiftHud_FilterMark);
            inventory=ui.Icon(pickup, UiId.ShiftHud_Inventory).rectTransform;
            inventory.GetComponent<Image>().color=HudFactory.Glass;
            inventory.pivot=new Vector2(1,0);
            inventory.anchoredPosition=new Vector2(-114,0);
            for (int i=0;i<contents.Length;i++)
            {
                var entry = contents[i] = ui.Rect(inventory, UiId.ShiftHud_Contents);
                ui.Item(entry, UiId.ShiftHud_Item, (Cargo)i);
                quantities[i] = ui.Label(entry, UiId.ShiftHud_Quantities, "");
                entry.gameObject.SetActive(false);
            }
            FitHud();
            text.Changed += Translate;
        }

        void FitHud()
        {
            float width=Screen.safeArea.width/canvas.scaleFactor;
            float shift=Mathf.Max(0,492-width/2);
            quest.transform.parent.GetComponent<RectTransform>().anchoredPosition=missionHome+Vector2.right*shift;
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
            menus?.FitStoreShade();
            if(quest) FitHud();
        }

        RectTransform finale;
        Text caption;

        public void BeginTour(string key, UnityEngine.Events.UnityAction skip)
        {
            play.gameObject.SetActive(false);
            finale = ui.Rect(root, UiId.ShiftHud_BeginTour_Finale);
            finale.anchorMin = Vector2.zero;
            finale.anchorMax = Vector2.one;
            var ribbon = ui.Icon(finale, UiId.ShiftHud_BeginTour_Ribbon);
            caption = ui.Label(ribbon.transform, UiId.ShiftHud_BeginTour_Caption, text[key]);
            var button = ui.Button(finale, UiId.ShiftHud_BeginTour_Button, skip);
            ui.Label(button, UiId.ShiftHud_BeginTour_Endskip, text["end.skip"]);
        }

        public void Caption(string key) => caption.text = text[key];

        public void ShowResults(int cleaned, UnityEngine.Events.UnityAction resume)
        {
            EndTour();
            play.gameObject.SetActive(false);
            finale = ui.Rect(root, UiId.ShiftHud_ShowResults_Finale);
            finale.anchorMin = Vector2.zero;
            finale.anchorMax = Vector2.one;
            var shade = finale.GetComponent<Image>();
            shade.color = new Color(.02f,.05f,.14f,.42f);
            var card = ui.Icon(finale, UiId.ShiftHud_ShowResults_Card).transform;
            ui.Icon(card, UiId.ShiftHud_ShowResults_Checklist);
            ui.Label(card, UiId.ShiftHud_ShowResults_Endtitle, text["end.title"]).color=Color.white;
            var line = ui.Label(card, UiId.ShiftHud_ShowResults_Line, text.Format("end.cleaned",cleaned));
            line.color = HudFactory.Pine;
            ui.Label(card, UiId.ShiftHud_ShowResults_Endgoods, text.Format("end.goods",factory.State.made,delivery.State.completed));
            string time = model.FullTimer ? text.Format("end.time",(int)model.Elapsed/60,(int)model.Elapsed%60)
                : text["end.legacy"];
            ui.Label(card, UiId.ShiftHud_ShowResults_Label, time);
            var next = ui.Button(card, UiId.ShiftHud_ShowResults_Next, resume);
            ui.Label(next, UiId.ShiftHud_ShowResults_Endplay, text["end.play"]);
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
            UpdateRewards(upkeep.Now);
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
            var key = salvage.AtAirport && salvage.Freight.Pending ? null : model.Tutorial.Hint(model,goal,prompt,delivery.State,delivery.Ready,upkeep.Open);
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
            float top = bounds.yMax - (key == null ? 80 : 215);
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
