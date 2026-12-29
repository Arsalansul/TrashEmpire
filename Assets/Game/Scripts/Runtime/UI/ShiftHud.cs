using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class ShiftHud : System.IDisposable
    {
        public Transform Play => play;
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
        readonly HudProgressBar bar;
        readonly HudMenus menus;
        public AdBreak TakeBreak()=>menus.TakeBreak();
        readonly CityPanel cityPanel;
        readonly RecipeSigns signs;
        readonly ProjectView projects;
        readonly RectTransform pickup, toggle, filters;
        readonly Text boosterTitle, boosterTime;
        (int walk,int plant,int crew) lastBoost;
        readonly CityUpkeep upkeep;
        readonly Text coach;
        readonly RectTransform coachCard;
        string lesson;
        readonly Text pickupState, filterLabel, projectTitle, album;
        readonly RectTransform entranceSign;
        readonly Text entranceHint;
        readonly RectTransform[] contents = new RectTransform[Backpack.Kinds];
        readonly Text[] quantities = new Text[Backpack.Kinds];
        readonly Image strike;
        readonly Text requestLabel, rewardLabel;
        readonly RectTransform rewardsButton;

        void UpdateRewards(long now)
        {
            bool show=park.Open && !delivery.Driving;
            if(rewardsButton.gameObject.activeSelf!=show) rewardsButton.gameObject.SetActive(show);
            if(!show) return;
            var state=yard.State.rewards;
            bool rank=yard.State.airportRestored && state.Ready(model.Config.rewards.Terms(state.rank));
            bool daily=state.DailyReady(model,now);
            rewardLabel.text=text[rank?"rewards.rankReady":daily?"rewards.today":"rewards.title"];
            rewardLabel.color=rank || daily ? new Color32(255,225,95,255) : Color.white;
            rewardsButton.anchoredPosition=new Vector2(143,delivery.State.completed>0?-228:-168);
        }
        readonly Image requestCoin;
        readonly RectTransform requestButton;
        int lastReward=-1, activeRequests, readyRequests;
        float requestPulse;

        void AnimateRequests()
        {
            if(requestPulse<=0 || !requestButton.gameObject.activeInHierarchy) return;
            var plan=upkeep.Plan.requests;
            requestPulse=Mathf.Max(0,requestPulse-Time.unscaledDeltaTime/Mathf.Max(.1f,plan.attentionSeconds));
            float wave=Mathf.Sin(requestPulse*Mathf.PI*2);
            float bounce=wave*wave*Mathf.Sqrt(requestPulse);
            requestButton.localScale=Vector3.one*(1+plan.attentionScale*bounce);
            requestCoin.rectTransform.localScale=Vector3.one*(1+.4f*bounce);
            requestButton.anchoredPosition=new Vector2(-11,-207+4*bounce);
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
            if(lastReward==reward) return;
            lastReward=reward;
            requestCoin.gameObject.SetActive(reward>0);
            requestLabel.rectTransform.anchoredPosition=reward>0 ? Vector2.right*21 : Vector2.zero;
            requestLabel.color=reward>0 ? new Color32(255,224,94,255) : Color.white;
            requestLabel.text=reward>0 ? text.Format("jobs.ready",reward) : text["jobs.title"];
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
            boosterTitle.rectTransform.anchoredPosition=new Vector2(13,timers.Length>0?11:0);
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
            salvageButton=ui.Button(play,new Vector2(.5f,0),0,84,372,76,() =>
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
            freightStatus.color=new Color32(255,222,112,255);
            freightStatus.transform.parent.gameObject.SetActive(false);
            entranceSign = ui.Icon(play,Glyph.Plate,0,0,246,70,Vector2.zero).rectTransform;
            entranceHint = ui.Label(entranceSign,text["yard.unlock"],0,0,226,60,21);
            entranceHint.color = new Color32(255,220,110,255);
            entranceSign.gameObject.SetActive(false);
            signs = new RecipeSigns(ui,play,text,navigation,model.Config,delivery,OpenOrder);
            var money = ui.Icon(play, Glyph.Plate, 118, -48, 188, 63, Vector2.up).transform;
            ui.Icon(money, Glyph.Coin, -71, 0, 72, 72);
            wallet = ui.Label(money, "", 24, 1, 132, 52, 34);

            var mission = ui.Button(play, Vector2.up, 143, -111, 258, 52, OpenObjective, Glyph.Plate);
            quest = ui.Label(mission.transform, "", 0, 0, 238, 41, 20);

            var status = ui.Icon(play, Glyph.Plate, 0, -49, 375, 86, HudFactory.Top).transform;
            ui.Icon(status, Glyph.Trees, -151, 1, 74, 72);
            district = ui.Label(status, text["district"], 26, 17, 295, 38, 29);
            bar = new HudProgressBar(ui,status,24,-17);
            progress = ui.Label(bar.Track, "", 0, 1, 268, 32, 21);
            progress.horizontalOverflow = HorizontalWrapMode.Overflow;
            var objective = ui.Icon(play, Glyph.Plate, 0, -121, 340, 54, HudFactory.Top).transform;
            orderButton = ui.Button(objective,HudFactory.Center,0,0,340,54,OpenOrder);
            orderButton.name="ObjectiveOrder";
            orderButton.gameObject.SetActive(false);
            bottleHint = ui.Icon(objective, Glyph.Bottle, -139, 1, 41, 46);
            cargoHint = ui.Icon(objective, Glyph.Pack, -139, 1, 41, 46);
            cargoHint.enabled = false;
            task = ui.Label(objective, "", 20, 1, 284, 46, 22);

            coachCard = ui.Icon(play, Glyph.Plate, 0, -180, 340, 62, HudFactory.Top).rectTransform;
            coach = ui.Label(coachCard, "", 0, 0, 318, 54, 19);
            coach.color = new Color32(255, 226, 113, 255);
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
            bag = ui.Icon(play, Glyph.Plate, 0, 0, 124, 46, Vector2.zero).rectTransform;
            ui.Icon(bag, Glyph.Pack, -38, 2, 46, 46);
            load = ui.Label(bag, "", 19, 1, 76, 37, 23);
            arrow = ui.Icon(play, Glyph.Arrow, 0, 0, 45, 45, Vector2.zero).rectTransform;
            menus = new HudMenus(store,navigation,ui, root, play, camera, model, joystick, text, yard, factory, delivery, upkeep, projects, opening,salvage);
            var plus=ui.Button(play,Vector2.up,245,-48,58,58,menus.Store);
            ui.Label(plus,"+",0,2,52,51,38);
            var projectButton = ui.Button(play,Vector2.up,143,-168,258,54,menus.Projects);
            rewardsButton=ui.Button(play,Vector2.up,143,-168,258,54,menus.Rewards);
            ui.Icon(rewardsButton,Glyph.Coin,-100,0,38,38);
            rewardLabel=ui.Label(rewardsButton,"",20,0,202,46,20);
            rewardsButton.gameObject.SetActive(false);
            var collection=ui.Button(play,Vector2.up,143,-288,258,54,()=>menus.Collection(-1));
            album=ui.Label(collection,"",0,0,240,44,20);
            collection.gameObject.SetActive(false);
            projectTitle = ui.Label(projectButton,text["city.projects"],0,0,236,44,20);
            cityPanel = new CityPanel(ui, play, text, model, upkeep, menus, camera);
            AddButton(Glyph.Map, Vector2.one, -152, -49, 96, 76, "", menus.Map);
            var requests=ui.Button(play,Vector2.one,-142,-207,262,60,menus.Requests);
            requestButton=requests;
            requests.name="Resident requests";
            requests.pivot=new Vector2(1,.5f);
            requests.anchoredPosition=new Vector2(-11,-207);
            requestCoin=ui.Icon(requests,Glyph.Coin,-102,0,40,40);
            requestCoin.raycastTarget=false;
            requestLabel=ui.Label(requests,"",0,0,200,48,22);
            requests.gameObject.SetActive(false);
            AddButton(Glyph.Gear, Vector2.one, -56, -49, 78, 76, "", menus.Settings);
            shopButton = AddButton(Glyph.Shop, Vector2.right, -216, 72, 136, 117, text["shop"], menus.Shop);
            teamButton = AddButton(Glyph.Team, Vector2.right, -78, 72, 132, 117, text["team"], menus.Team);
            pickup = ui.Rect(play, "Pickup", Vector2.right, -129, 169, 234, 68);
            toggle = ui.Button(pickup, HudFactory.Center, -61, 0, 112, 68,
                () => model.TogglePickup(PickupBlock.Paused), sound: Sound.Toggle);
            pickupState = ui.Label(toggle, "", 20, 0, 62, 48, 18);
            var magnet = ui.Rect(toggle, "Magnet", HudFactory.Center, -30, 0, 42, 42);
            magnet.localRotation = Quaternion.Euler(0,0,-32);
            var red = new Color32(255,82,68,255);
            Image Bar(int x, int y, int w, int h, Color color)
            {
                var image = ui.Rect(magnet,"Bar",HudFactory.Center,x,y,w,h).gameObject.AddComponent<Image>();
                image.color = color;
                image.raycastTarget = false;
                return image;
            }
            Bar(0,-14,36,10,red);
            foreach (int x in new[] {-13,13})
            {
                Bar(x,0,10,21,red);
                Bar(x,15,10,9,Color.white);
            }
            strike = Bar(0,0,5,55,Color.white);
            strike.transform.localRotation = Quaternion.Euler(0,0,74);
            var boosters=ui.Button(pickup,HudFactory.Center,-184,0,126,68,menus.Boosters);
            boosters.name="Boosters";
            void BoltPart(float x,float y,float w,float h,float angle)
            {
                var bar=ui.Rect(boosters,"Bolt",HudFactory.Center,-44+x,y,w,h).gameObject.AddComponent<Image>();
                bar.raycastTarget=false;
                bar.color=new Color32(255,222,45,255);
                bar.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
            }
            BoltPart(-3,7,8,17,-32);
            BoltPart(0,0,17,6,0);
            BoltPart(2,-7,6,17,-34);
            boosterTitle=ui.Label(boosters,text["boost.title"],13,0,88,32,19);
            boosterTime=ui.Label(boosters,"",0,-15,114,23,16);
            boosterTime.color=new Color32(255,229,112,255);
            filters = ui.Button(pickup,HudFactory.Center,59,0,116,68,menus.PickupFilters,Glyph.Plate);
            filterLabel = ui.Label(filters,"",0,0,106,46,21);
            for (int i=0;i<contents.Length;i++)
            {
                var entry = contents[i] = ui.Icon(pickup,Glyph.Plate,0,0,70,42).rectTransform;
                ui.Item(entry,(Cargo)i,-15,0,32);
                quantities[i] = ui.Label(entry,"",15,0,32,34,18);
                entry.gameObject.SetActive(false);
            }
            text.Changed += Translate;
        }

        RectTransform AddButton(Glyph icon, Vector2 anchor, int x, int y, int w, int h, string title, UnityEngine.Events.UnityAction action)
        {
            bool large = title.Length > 0;
            var button = ui.Button(play, anchor, x, y, w, h, action, large ? Glyph.Blue : Glyph.Plate);
            ui.Icon(button, icon, 0, large ? 16 : 1, large ? 78 : 56, large ? 72 : 56);
            if (large) ui.Label(button, title, 0, -30, 130, 38, 23);
            return button;
        }

        void Translate()
        {
            if (lesson != null) coach.text = text[lesson];
            entranceHint.text = text["yard.unlock"];
            lastFreight=-1;
            signs.Translate();
            boosterTitle.text=text["boost.title"];
            lastReward=-1;
            projectTitle.text = text["city.projects"];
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
            ui.Icon(card,Glyph.Trees,0,217,106,102);
            ui.Label(card,text["end.title"],0,129,565,69,40);
            var line = ui.Label(card,text.Format("end.cleaned",cleaned),0,66,570,47,28);
            line.color = new Color32(174,247,94,255);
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

        Product? announced;
        float highlightTime;
        bool highlightTeam;

        void CheckPurchase()
        {
            var next = menus.Offers.Next();
            if (!next.HasValue || !next.Value.Open || model.Cash < next.Value.Due)
            {
                highlightTime = 0;
                return;
            }
            if (announced == next.Value.Id) return;
            announced = next.Value.Id;
            highlightTeam = next.Value.Team;
            highlightTime = model.Config.feedback.purchaseHintSeconds;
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
            projectTitle.transform.parent.gameObject.SetActive(delivery.State.completed>0 && !delivery.Driving);
            pickup.gameObject.SetActive(!delivery.Driving);
            strike.enabled = !model.AutoPickup;
            pickupState.text = text[model.AutoPickup ? "pickup.on" : "pickup.off"];
            filterLabel.text = text["pickup.custom"];
            filterLabel.color = (model.Blocked & PickupBlock.Materials) != 0
                ? new Color32(255,215,93,255) : Color.white;
            int index = 0;
            for (int i=0;i<contents.Length;i++)
            {
                int count = model.Amount((Cargo)i);
                bool show = count > 0 && (model.Mixed || model.BoxesPerSlot > 1 && i == (int)Cargo.Cardboard);
                var item = contents[i];
                if (show != item.gameObject.activeSelf) item.gameObject.SetActive(show);
                if (!show) continue;
                item.anchoredPosition = new Vector2(82-78*(index%3),62+46*(index/3));
                quantities[i].text = count.ToString();
                index++;
            }
            pickupState.color = model.AutoPickup ? Color.white : new Color32(255,210,107,255);
            shopButton.gameObject.SetActive(!delivery.Driving);
            teamButton.gameObject.SetActive(!delivery.Driving);
            CheckPurchase();
            wallet.text = text.Format("cash", model.Cash);
            load.text = text.Format("load", model.VisibleLoad, model.Slots);
            load.color = model.VisibleLoad >= model.Slots ? new Color32(255, 222, 68, 255) : Color.white;
            RefreshDistrict();
            var quests = model.Config.district.quests;
            if (delivery.State.phase == Trip.Returning)
                quest.text = text.Format("trip.paid",delivery.Value);
            else if (delivery.Driving || delivery.Loading)
                quest.text = text.Format("order.loaded",delivery.State.loaded,delivery.Required);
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
            if (delivery.Driving || delivery.Loading)
            {
                district.text = text[delivery.Driving ? delivery.Hint :
                    delivery.Ready ? "freight.full" : "freight.title"];
                DrawProgress(delivery.Progress);
                if (delivery.Loading) progress.text = text.Format("freight.loaded",delivery.State.loaded,delivery.Required);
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
            bar.Set(fraction);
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
            highlightTime = Mathf.Max(0,highlightTime-Time.deltaTime);
            shopButton.localScale = Vector3.one * (buying || highlightTime>0 && !highlightTeam ? 1 + pulse : 1);
            teamButton.localScale = Vector3.one * (highlightTime>0 && highlightTeam ? 1 + pulse : 1);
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
            cargoHint.enabled = prompt != null && (prompt.StartsWith("nav.", System.StringComparison.Ordinal) || prompt.StartsWith("yard.", System.StringComparison.Ordinal) || prompt.StartsWith("trade.", System.StringComparison.Ordinal) || prompt.StartsWith("works.", System.StringComparison.Ordinal) || prompt.StartsWith("trip.", System.StringComparison.Ordinal)) && prompt != "yard.plastic";
            bottleHint.enabled = !cargoHint.enabled;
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
            Vector2 feet = Local(delivery.Driving ? delivery.Position : actor.position);
            bag.anchoredPosition = feet + Vector2.up * (model.Config.bagOffset + Mathf.Max(0, model.VisibleLoad - model.Config.visibleStackBase) * model.Config.bagRisePerItem);
            var bounds = play.rect;
            var origin = feet + bounds.min;
            float radius = bag.gameObject.activeSelf ? bag.rect.width / 2 : bag.rect.height;
            float head = bag.gameObject.activeSelf ? bag.anchoredPosition.y - feet.y + bag.rect.height / 2 : model.Config.bagOffset;
            var player = Rect.MinMaxRect(origin.x-radius-10,origin.y-12,origin.x+radius+10,origin.y+head+10);
            PlayerBounds = player;
            float top = bounds.yMax - (cityPanel.AlertVisible ? 270 : key == null ? 158 : 215);
            signs.Track(camera,play,delivery.Driving,player,top);
            cityPanel.Track(player,bounds,top,origin);
            string gateKey = yard.GateHint(out var gatePoint);
            bool showEntrance = !delivery.Driving && gateKey != null;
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
            if (offer || delivery.CanBoard && hint == "trip.board")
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
