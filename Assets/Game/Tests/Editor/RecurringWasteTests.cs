using NUnit.Framework;
using UnityEditor.SceneManagement;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public sealed class RecurringWasteTests
    {
        sealed class View : IAssistantView
        {
            public Cargo shown;
            public void Pickup() { }
            public void SetLoad(int count,int capacity,Cargo cargo = Cargo.Bottle) => shown = cargo;
        }

        GameObject root;
        CityShift city;
        ShiftModel model;
        CityUpkeep upkeep;
        BottleField field;
        ResidentPlan plan;
        ParkSession park;
        Playground yard;
        MarketSession market;

        static RectTransform TestPanel(Transform parent,string name,float width,float height)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.sizeDelta=new Vector2(width,height);
            return rect;
        }

        Transform Point(float x)
        {
            var t = new GameObject().transform;
            t.SetParent(root.transform);
            t.position = Vector3.right*x;
            return t;
        }

        [SetUp]
        public void Setup()
        {
            root = new GameObject("Street");
            city = root.AddComponent<CityShift>();
            var c = city.config = AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset");
            plan = c.residents;
            city.worker = Point(-20);
            city.helper = Point(-30);
            city.bottlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Plastic.prefab").transform;
            city.plastic = new Transform[40];
            for (int i = 0; i < city.plastic.Length; i++) city.plastic[i] = Point(i*4);
            var stack = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Market stack.prefab"),root.transform);
            city.marketPiles = new[] { stack.GetComponent<BoxCollider>() };
            model = new ShiftModel(40,c,new ProductionLine(c.crusherRecipe));
            park = new ParkSession(model,city,c.park);
            yard = new Playground(c.playground,park,model,city);
            market = new MarketSession(city,model,yard);
            upkeep = new CityUpkeep(city,model,park,yard,market,new SystemTimeProvider());
            field = new BottleField(city.plastic,new[] {Point(-40)},city.bottlePrefab,root.transform,c,upkeep);
            foreach (var item in city.plastic) field.Take(item);
            model.Restore(new ShiftSnapshot {street=new bool[40],completed=c.district.quests.Length,next=Upgrade.Complete});
            upkeep.Tick(plan.litterSeconds*3,false,null,field);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HelperChainsNearbyPickupsAndKeepsPartialLoad(bool playerTakesNext)
        {
            var c=city.config;
            int capacity=model.HelperSlots;
            var street=new Transform[capacity+1];
            for(int i=0;i<street.Length;i++)
            {
                street[i]=Point(i*c.assistantSearchRadius*.6f);
                street[i].position+=Vector3.back*15;
            }
            if (playerTakesNext)
                for(int i=2;i<street.Length;i++) street[i].position+=Vector3.right*30;
            var local=new BottleField(street,new[]{Point(-40)},city.bottlePrefab,root.transform,c);
            city.helper.position=street[0].position;
            AssistantDriver Create() => new AssistantDriver(city.helper,new View(),local,model,city.sale);
            var driver=Create();
            driver.Tick(.1f);
            Assert.AreEqual(1,driver.Load);
            Assert.False(driver.Returning);
            Assert.AreSame(street[1],local.Reserved);
            driver=Create();
            driver.Restore(false,1);
            if (playerTakesNext) local.Take(street[1]);
            for(int i=0;i<300 && !driver.Returning;i++) driver.Tick(.05f);
            Assert.True(driver.Returning);
            Assert.AreEqual(playerTakesNext ? 1 : capacity,driver.Load);
            Assert.IsNull(local.Reserved);
            Assert.False(local.Vacant(capacity));
            int sold=model.Sold+driver.Load;
            for(int i=0;i<300 && driver.Returning;i++) driver.Tick(.05f);
            Assert.AreEqual(sold,model.Sold);
        }

        [Test]
        public void SorterExplainsWhenToWaitOrCollect()
        {
            var p=city.config.factory;
            var queue=new StationStatus(Recipe.Glass,p.capacity,1,0,p.sortSeconds,0);
            var full=new StationStatus(Recipe.Glass,p.capacity,1,p.SortedCapacity,p.sortSeconds,0,true);
            Assert.IsNull(queue.Warning(model).action);
            model.Add(Cargo.Glass);
            Assert.AreEqual("recipe.wait",queue.Warning(model).action);
            Assert.AreEqual("recipe.takeGlass",full.Warning(model).action);
            model.ReservedOutput=Stop.Molder;
            Assert.AreEqual("recipe.route",full.Warning(model).action);
            model.ReservedOutput=null;
            for(int i=1;i<model.Slots;i++) model.Add(Cargo.Glass);
            Assert.AreEqual("recipe.space",full.Warning(model).action);
        }

        [TestCase(24)]
        [TestCase(12)]
        public void UpgradedLoadsUseTwoBalancedColumns(int capacity)
        {
            var config = city.config;
            for (int slot=0;slot<capacity;slot++)
            {
                var pos = CollectorView.Position(slot,true,config);
                Assert.AreEqual((slot/2)*config.stackSpacing,pos.y);
                Assert.AreEqual((slot%2==0 ? -1 : 1)*config.stackWidth/2,pos.x);
                Assert.AreEqual(Vector3.up*(slot*config.stackSpacing),CollectorView.Position(slot,false,config));
            }
        }

        [Test]
        public void EquipmentPreservesFullBagAndDoesNotAllowPaidCleaning()
        {
            var save=model.Capture();
            save.street=new bool[city.plastic.Length];
            save.cash=20000;
            model.Restore(save);
            Assert.False(upkeep.Service(0));
            Assert.False(model.BuyGear(Gear.Pack,0));
            foreach (Gear gear in System.Enum.GetValues(typeof(Gear)))
            {
                for(int i=1;i<=3;i++) Assert.True(model.BuyGear(gear,i));
                Assert.False(model.BuyGear(gear,3));
            }
            Assert.AreEqual(5600,model.Cash);
            for(int i=0;i<24;i++) model.Add(Cargo.Bottle);
            save=model.Capture();
            save.street=new bool[city.plastic.Length];
            save=JsonUtility.FromJson<ShiftSnapshot>(JsonUtility.ToJson(save));
            Assert.True(Backpack.Valid(save,city.config));
            model.Restore(save);
            Assert.True(model.Full);
            Assert.AreEqual(24,model.Count);
            Assert.AreEqual(12,model.HelperSlots);
            Assert.AreEqual(4,model.Radius);
            Assert.AreEqual(20,model.PullSpeed);
            Assert.Less(model.PickupInterval,city.config.pickupInterval);
        }

        [Test]
        public void PlayerCanTakeTheHelpersTargetAndHelperCanRetarget()
        {
            var target = field.Reserve(city.helper.position);
            Assert.IsNotNull(target);
            var kind = field.Kind(target);
            city.worker.position = target.position;
            Assert.True(upkeep.TryCollect(field));
            Assert.AreEqual(1, model.Amount(kind));
            Assert.IsNull(field.Reserved);
            Assert.False(target.gameObject.activeSelf);
            var next = field.Reserve(city.helper.position);
            Assert.IsNotNull(next);
            Assert.AreNotSame(target, next);
        }

        [Test]
        public void CatalogHonorsPurchaseOrderContributionsAndParkGate()
        {
            var config = city.config;
            var factory = new FactorySession(upkeep,city,config.factory,model,yard,park,market,null);
            var catalog = new UpgradeCatalog(model,yard,factory);
            void Restore(Upgrade next,int cash) => model.Restore(new ShiftSnapshot
            {
                next=next,cash=cash,street=new bool[40],completed=config.district.quests.Length
            });
            Restore(Upgrade.Backpack,config.backpackCost+1);
            Assert.AreEqual(Product.Pack,catalog.Next().Value.Id);
            catalog.Purchase(Product.Assistant);
            Assert.AreEqual(Upgrade.Backpack,model.Next);
            catalog.Purchase(Product.Pack);
            catalog.Purchase(Product.Crusher);
            Assert.AreEqual(1,catalog.Get(Product.Crusher).Paid);
            Assert.AreEqual(config.crusherCost-1,catalog.Get(Product.Crusher).Due);
            Assert.False(catalog.Get(Product.Assistant).Open);
            Restore(Upgrade.Park,config.parkCost);
            catalog.Purchase(Product.Park);
            Assert.AreEqual(config.parkCost,model.Cash);
            var nav=Navigation();
            nav.GuideToPark();
            var target=Vector3.one;
            string hint=null;
            nav.Guide(ref target,ref hint);
            Assert.AreEqual(city.gate,target);
            Assert.AreEqual("nav.parkGate",hint);
            Assert.False(catalog.Get(Product.Press).Open);
            Restore(Upgrade.Complete,config.playground.pressCost);
            park.Capture().running=true;
            Assert.False(catalog.Get(Product.Press).Open);
            System.Array.Fill(yard.State.cleared,true);
            catalog.Purchase(Product.Press);
            Assert.True(yard.Built);
            Assert.AreEqual(Product.Loader,catalog.Next().Value.Id);
            Assert.False(catalog.Get(Product.Sorter).Open);
        }

        [Test]
        public void EastBridgeAndAirportRoadWorkInBothDirections()
        {
            var p=city.config.salvage;
            Assert.Greater(p.gateX,city.config.halfWidth);
            Vector3 Walk(Vector3 start,Vector3 goal,bool open)
            {
                for(int i=0;i<600 && start!=goal;i++)
                    start=p.Move(start,Vector3.MoveTowards(start,goal,.15f),open);
                return start;
            }
            var yardCenter=p.Yard(0,0);
            Assert.AreEqual(yardCenter,Walk(p.Entry,yardCenter,false));
            Assert.AreEqual(p.Entry,Walk(yardCenter,p.Entry,false));
            Assert.False(p.AtAirport(Walk(yardCenter,p.AirDoor,false)));
            Assert.AreEqual(p.AirDoor,Walk(yardCenter,p.AirDoor,true));
            Assert.AreEqual(yardCenter,Walk(p.AirDoor,yardCenter,true));
            Assert.AreEqual(yardCenter,p.RelocateLegacy(new Vector3(-64,0,-12)));
            Assert.AreEqual(p.Air(0,0),p.RelocateLegacy(new Vector3(-64,0,21)));
        }

        [Test]
        public void ScrapyardCanBePurchasedFromMapOnceAndAnnouncesAcrossSaves()
        {
            var plan=city.config.salvage;
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed=city.config.playground.seats;
            var session=new SalvageSession(model,yard,city);
            yard.State.factory.delivery.completed=plan.trips;
            model.ContractIncome(plan.admission-1);
            Assert.False(session.TryAnnounce(out _));
            Assert.False(session.TryUnlock(false));
            model.ContractIncome(1);
            yard.State.factory.delivery.phase=Trip.Returning;
            Assert.False(session.TryAnnounce(out _));
            yard.State.factory.delivery.phase=Trip.Available;
            Assert.True(session.TryAnnounce(out bool airport));
            Assert.False(airport);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            Assert.False(session.TryAnnounce(out _));
            Assert.True(session.TryUnlock(false));
            Assert.Zero(model.Cash);
            model.ContractIncome(plan.admission);
            Assert.False(session.TryUnlock(false));
            Assert.AreEqual(plan.admission,model.Cash);
            Assert.True(yard.State.salvageOpen);
        }

        [Test]
        public void ReadyMarkerIsReusableAndDoesNotBlockIconClicks()
        {
            using var ui=new HudFactory(new YardAudio());
            var button=ui.Button(root.transform,UiId.ShiftHud_RewardsButton,()=>{});
            var icon=ui.Icon(button,UiId.ShiftHud_Gift);
            var motion=HudIconMotion.Attach(icon);
            Assert.IsFalse(motion.Ready);
            motion.SetReady(ui,true);
            var dot=button.Find("Action ready");
            Assert.IsTrue(dot.gameObject.activeSelf);
            Assert.IsFalse(dot.GetComponentsInChildren<UnityEngine.UI.Graphic>().Any(g=>g.raycastTarget));
            motion.SetReady(ui,false);
            Assert.IsFalse(dot.gameObject.activeSelf);
            motion.SetReady(ui,true);
            Assert.AreSame(dot,button.Find("Action ready"));
            Assert.AreEqual(2,button.childCount);
        }

        sealed class YardAudio : IGameAudio
        {
            public void SetMusic(MusicZone zone) {}
            public void Play(Sound sound) {}
        }

        SalvageSession PrepareScrapyard()
        {
            var p=city.config.salvage;
            Transform Place(string key,float x,float z){
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Environment/"+key+".prefab");
                return Object.Instantiate(prefab,p.Yard(x,z),Quaternion.identity,root.transform).transform;
            }
            city.salvageTow=Place("Recovery truck",5,-9);
            city.salvagePress=Place("Hydraulic baler",-8,8);
            city.salvageFurnace=Place("Scrap furnace",8,8);
            city.salvageGate=Point(p.gateX).gameObject;
            city.airGate=Point(0).gameObject;
            city.airGate.transform.position=p.YardDoor;
            city.airParts=System.Array.Empty<GameObject>();
            city.wreckParts=new GameObject[12];
            for(int i=0;i<12;i++){
                string key=new[]{"wheels","hood","cab","frame"}[i%4];
                city.wreckParts[i]=Place("Salvage "+key+(i%4==0?"":" "+i/4),(i/4-1)*p.spacing,0).gameObject;
                city.wreckParts[i].transform.rotation=Quaternion.Euler(0,32,0);
            }
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed=city.config.playground.seats;
            yard.State.salvageOpen=true;
            return new SalvageSession(model,yard,city);
        }

        [Test]
        public void SalvageWorkCommitsOnceAfterAnimation()
        {
            var session=PrepareScrapyard();
            var p=city.config.salvage;
            var view=new SalvageAnimation(session,city,yard,new YardAudio());
            var s=yard.State;
            s.salvageMask=1;
            session.Refresh();
            city.worker.position=p.Yard(-p.spacing,-2.5f);
            void Work(float seconds,int before,int after){
                session.Guide();
                city.worker.position=session.Target;
                session.Act();
                Assert.True(session.Busy);
                for(int n=1;n<=9;n++){
                    session.Tick(seconds*.1f);
                    view.Tick(seconds*.1f);
                    session.Act();
                    Assert.AreEqual(before,s.scrapStep);
                    if(n==5){
                        var saved=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(s));
                        Assert.AreEqual(before,saved.scrapStep);
                        if(before==0) Assert.AreEqual(1,saved.salvageMask);
                        if(before==2) Assert.Less(city.salvagePress.GetChild(0).localPosition.y,-.5f);
                    }
                }
                session.Tick(seconds*.11f);
                view.Tick(seconds*.11f);
                Assert.False(session.Busy);
                Assert.AreEqual(after,s.scrapStep);
            }
            Work(p.stripSeconds,0,2);
            Assert.AreEqual(3,s.salvageMask);
            Work(p.pressSeconds,2,3);
            Work(p.meltSeconds,3,4);
            Assert.AreSame(p.ingots,CollectorView.SalvageSource(s,city));
            Assert.AreEqual(Vector3.zero,city.salvagePress.GetChild(0).localPosition);
        }

        [Test]
        public void ScrapHaulerQueuesFramesAndPaysOnceAcrossReload()
        {
            var session=PrepareScrapyard();
            var p=city.config.salvage;
            var route=session.Hauler;
            Assert.False(route.Hire());
            model.ContractIncome(p.haulerCost);
            Assert.True(route.Hire());
            Assert.False(route.Hire());
            var view=new SalvageAnimation(session,city,yard,new YardAudio());
            city.worker.position=p.Yard(-8,5);
            for(int i=0;i<2;i++){
                yard.State.salvageMask|=15<<(4*i);
                yard.State.pendingFrame=true;
                yard.State.carriedSection=4*(i+1);
                yard.State.scrapStep=2;
                session.Act();
                session.Tick(p.pressSeconds);
                view.Tick(.1f);
                Assert.Zero(yard.State.scrapStep);
                Assert.AreEqual(-1,session.RequestedBay);
            }
            Assert.AreEqual(2,route.Count);
            session.Tick(route.Arrival+.1f-route.Time);
            Assert.True(route.Smelting);
            view.Tick(.1f);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            Assert.True(route.Smelting);
            session.Tick(route.Duration-route.Time+.01f);
            Assert.AreEqual(p.frameReward,model.Cash);
            Assert.False(session.RewardPending);
            Assert.AreEqual(0,session.RequestedBay);
            Assert.AreEqual(1,route.Count);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            session.Tick(100);
            session.Tick(100);
            Assert.AreEqual(2*p.frameReward,model.Cash);
            Assert.False(session.RewardPending);
            Assert.AreEqual(2,yard.State.vehicles);
            Assert.Zero(route.Count);
        }

        [Test]
        public void RareCarsSurviveReloadAndOnlyChargeOnce()
        {
            var session=PrepareScrapyard();
            var p=city.config.salvage;
            yard.State.salvageMask=0xfff;
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            for(int i=0;i<3;i++){
                city.worker.position=p.Yard(0,-8);
                Assert.True(session.Deliver(i));
                city.worker.position=p.Yard((i-1)*p.spacing,-2.5f);
                session.Guide();
                Assert.True(session.CanRestore);
                Assert.False(session.RestoreCar(i));
                model.ContractIncome(p.restorationCost);
                Assert.True(session.RestoreCar(i));
                Assert.False(session.RestoreCar(i));
                Assert.Zero(model.Cash);
                yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
                Assert.True(session.Collected(i));
                Assert.False(session.Rare(i));
                Assert.Zero(yard.State.vehicles);
            }
            Assert.AreEqual(7,yard.State.collectionMask);
        }

        [Test]
        public void TowResumesFromSoldFrameAndWaitsForClearBay()
        {
            var session=PrepareScrapyard();
            var p=city.config.salvage;
            var s=yard.State;
            s.salvageMask=0xf31;
            s.pendingFrame=true;
            s.carriedSection=12;
            s.scrapStep=4;
            Assert.AreEqual(-1,session.RequestedBay);
            session.Guide();
            city.worker.position=p.Yard(11,-6.4f);
            session.Act();
            Assert.AreEqual(1,s.vehicles);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(s)));
            session.Refresh();
            Assert.AreEqual(2,session.RequestedBay);
            Assert.Zero(model.Cash);
            Assert.True(session.RewardPending);
            using var ads=new AdService(new DisabledAds("None"),model,park,null);
            Assert.True(ads.PreviewDouble(ClaimVideo.Frame,session.FrameReward,session.ClaimFrame));
            Assert.False(session.ClaimFrame());
            Assert.AreEqual(2*p.frameReward,model.Cash);
            var tow=new ScrapTow(city,session);
            var home=city.salvageTow.position;
            city.worker.position=p.Yard(p.spacing,0);
            for(int i=0;i<500;i++) tow.Tick(.05f);
            Assert.AreNotEqual(home,city.salvageTow.position);
            Assert.False(city.wreckParts[11].activeSelf);
            city.worker.position=p.Yard(0,-8);
            for(int i=0;i<500;i++) tow.Tick(.05f);
            Assert.AreEqual(home,city.salvageTow.position);
            Assert.True(city.wreckParts[11].activeSelf);
            Assert.AreEqual(0x31,yard.State.salvageMask);
            Assert.False(session.Deliver(2));
            Assert.AreEqual(1,yard.State.vehicles);
        }

        // Straight-line movement between interaction points. No income from other districts.
        [TestCase(false)]
        [TestCase(true)]
        public void AirportRunFromEmptyWallet(bool automate)
        {
            var session=PrepareScrapyard();
            var tow=new ScrapTow(city,session);
            var s=yard.State;
            var c=city.config;
            var p=c.salvage;
            var jobs=s.requests;
            city.worker.position=p.Yard(-p.spacing,-2.5f);
            const float dt=.1f;
            int premiums=0;
            for(int step=0;step<18000;step++){
                long now=(long)(step*dt);
                jobs.Issue(5,c.residents.requests,false,now);
                if(jobs.Claim(5,model,now)) premiums++;
                if(automate && !s.haulerHired && model.Cash>=p.haulerCost && s.scrapStep==0)
                    Assert.True(session.Hauler.Hire());
                if(session.CanUnlock(true)){
                    Debug.Log($"AIRRUN automation={automate} seconds={now} vehicles={s.vehicles} rewards={premiums} cash={model.Cash}");
                    Assert.AreEqual(automate,s.haulerHired);
                    Assert.True(session.TryUnlock(true));
                    return;
                }
                if(!session.Busy){
                    session.Guide();
                    city.worker.position=Vector3.MoveTowards(city.worker.position,session.Target,c.moveSpeed*dt);
                    if(city.worker.position==session.Target) session.Act();
                    if(session.FrameReward>0) Assert.True(session.ClaimFrame());
                }
                session.Tick(dt);
                tow.Tick(dt);
            }
            Assert.Fail($"Airport unreachable: {s.vehicles} vehicles, {model.Cash} cash, {session.Hint}");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SalvageGatesAndSectionPaymentsSurviveReload(bool rewarded)
        {
            var p=city.config.salvage;
            city.salvageGate=Point(p.gateX).gameObject;
            city.airGate=Point(p.salvageCenter.x).gameObject;
            city.airGate.transform.position=p.YardDoor;
            city.wreckParts=System.Array.ConvertAll(new int[12],i=>Point(0).gameObject);
            city.airParts=System.Array.ConvertAll(new int[6],i=>Point(0).gameObject);
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed=city.config.playground.seats;
            var session=new SalvageSession(model,yard,city);
            model.ContractIncome(p.admission+p.flightsCost);
            city.worker.position=city.salvageGate.transform.position;
            session.Act();
            Assert.False(yard.State.salvageOpen);
            yard.State.factory.delivery.completed=p.trips;
            session.Act();
            Assert.True(yard.State.salvageOpen);
            void Work()
            {
                session.Guide();
                city.worker.position=session.Target;
                session.Act();
                session.Tick(10);
                if(session.FrameReward>0) Assert.True(session.ClaimFrame());
            }
            city.worker.position=p.Yard(7,-3);
            Work();
            Assert.AreSame(p.tires,CollectorView.SalvageSource(yard.State,city));
            Work();
            Assert.IsNull(CollectorView.SalvageSource(yard.State,city));
            city.worker.position=p.Yard(7,-3);
            Work();
            var saved=JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State));
            Assert.AreSame(city.wreckParts[9],CollectorView.SalvageSource(saved,city));
            Work();
            Assert.AreSame(p.compacted,CollectorView.SalvageSource(yard.State,city));
            Work();
            Assert.AreSame(p.ingots,CollectorView.SalvageSource(yard.State,city));
            Work();
            Assert.IsNull(CollectorView.SalvageSource(yard.State,city));
            for(int i=6;i<42;i++) Work();
            Assert.AreEqual(3,yard.State.vehicles);
            city.worker.position=city.airGate.transform.position;
            session.Act();
            Assert.True(yard.State.airportOpen);
            city.worker.position=p.Air(0,-13);
            Work();
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            session.Refresh();
            Assert.False(city.airParts[2].activeSelf);
            Assert.AreSame(p.electronics,CollectorView.SalvageSource(yard.State,city));
            for(int i=0;i<12;i++) Work();
            Assert.True(yard.State.airportRestored);
            int cash=model.Cash;
            session.Act();
            Assert.AreEqual(cash,model.Cash);
            Assert.AreEqual(p.aircraftReward+3*(p.tireReward+2*p.metalReward+p.frameReward),cash);
            session.AcknowledgeDeparture();
            Work();
            Assert.True(yard.State.aircraftContract);
            Work();
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            Assert.AreEqual(p.aircraftContractReward,session.FlightReward);
            for(int i=0;i<11;i++) Work();
            Assert.True(session.FlightReady);
            Assert.AreEqual(cash,model.Cash);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            Assert.True(session.RewardPending);
            if(rewarded){
                park.Capture().running=true;
                model.Boosts.Tick(model.Config.ads.firstSeconds);
                var fake=new VideoStub();
                using var ads=new AdService(fake,model,park,null);
                ads.Double(ClaimVideo.Airport,session.FlightReward,session.ClaimFlight,_=>{});
                fake.complete(AdResult.Rewarded);
                fake.complete(AdResult.Rewarded);
                Assert.False(session.ClaimFlight());
            }else Assert.True(session.ClaimFlight());
            Assert.False(yard.State.aircraftContract);
            Assert.True(yard.State.airportRestored);
            Assert.False(session.DeparturePending);
            session.Act();
            Assert.AreEqual(cash+(rewarded?2:1)*p.aircraftContractReward,model.Cash);
            Assert.AreEqual(1,yard.State.rewards.flights);
        }

        [Test]
        public void AirportFreightResumesMidTripAndBlocksTowerUntilLastDrop()
        {
            var session=PrepareScrapyard();
            var plan=city.config.salvage;
            city.airParts=System.Array.ConvertAll(new int[6],_=>Point(0).gameObject);
            yard.State.airportOpen=true;
            yard.State.planeMask=63;
            city.worker.position=plan.Air(12,8);
            var freight=session.Freight;
            freight.Enqueue(2);
            freight.Enqueue(0);
            session.Tick(.7f);
            var position=freight.Position(freight.Time);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            Assert.AreEqual(2,freight.Section);
            Assert.AreEqual(position,freight.Position(freight.Time));
            session.Tick(freight.Duration-freight.Time+.1f);
            Assert.AreEqual(0,freight.Section);
            session.Act();
            Assert.AreEqual("air.wait",session.Hint);
            Assert.False(yard.State.airportRestored);
            session.Tick(60);
            Assert.False(freight.Pending);
            session.Act();
            Assert.True(session.DeparturePending);
            session.AcknowledgeDeparture();
            session.Act();
            Assert.False(session.DeparturePending);
            Assert.AreEqual(plan.aircraftReward,model.Cash);
        }

        CityNavigation Navigation()
        {
            city.marketSale=Point(15);
            city.deliveryVan=Point(20);
            var factory=new FactorySession(upkeep,city,city.config.factory,model,yard,park,market,null);
            var delivery=new DeliverySession(city,null,model,factory,yard,null,null,city.config.delivery);
            return new CityNavigation(city,model,upkeep,yard,factory,delivery);
        }

        [TestCase(1280,720)]
        [TestCase(950,640)]
        [TestCase(950,1500)]
        public void MapNamesStayInsideMapAndClearPins(int width,int height)
        {
            model.AdvanceProduction(plan.tutorialSeconds);
            park.Capture().running=true;
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed=city.config.playground.seats;
            market.Restore(new[]{int.MaxValue});
            yard.State.factory.sortingPaid=city.config.factory.sortingCost;
            city.sale=new Vector3(0,0,-12.44f);
            city.crusher=new Vector3(-12.55f,0,-15);
            var nav=Navigation();
            nav.Places[(int)Stop.Glass]=new CityNavigation.Place(Stop.Glass,new Vector3(-9.6f,0,34),1,-1,Kiosk.Market,Cargo.Glass);
            city.worker.position=new Vector3(-35,0,9);
            var cam=new GameObject("Map camera").AddComponent<Camera>();
            cam.transform.SetParent(root.transform,false);
            var canvas=new GameObject("Map canvas",typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(root.transform,false);
            using var ui=new HudFactory(new YardAudio());
            var panel=TestPanel(canvas.transform,"Map",width,height);
            var text=new GameText(city.config,new PlayerPrefsStorage());
            new NavigationMap(ui,text,nav,upkeep,cam,panel,()=>{},_=>{}).Draw(()=>{},_=>{},()=>{});
            Rect Bounds(RectTransform r){
                var size=Vector2.Scale(r.rect.size,r.localScale);
                return new Rect(r.anchoredPosition-size*.5f,size);
            }
            for(int i=0;i<ResidentState.Areas;i++){
                var badge=panel.Find("District "+i) as RectTransform;
                Assert.IsNotNull(badge);
                var r=Bounds(badge);
                Assert.True(panel.rect.Contains(r.min) && panel.rect.Contains(r.max));
                Assert.AreEqual(text["civic.area"+i],badge.GetComponentInChildren<UnityEngine.UI.Text>().text);
                foreach(RectTransform other in panel){
                    if(other==badge || other.anchorMin!=HudFactory.Center || other.name=="Leader") continue;
                    Assert.False(r.Overlaps(Bounds(other)),i+" "+r+" overlaps "+other.name+" "+Bounds(other));
                }
            }
        }

        [Test]
        public void MapRespectsLocksAndReturnsToAutoAtTheCounter()
        {
            var nav=Navigation();
            var counter=System.Array.Find(nav.Places,p=>p.Id==Stop.Glass);
            nav.Choose(counter);
            Assert.IsNull(nav.Selected);
            park.Capture().running=true;
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed=city.config.playground.seats;
            yard.Refresh();
            nav.Choose(counter);
            string hint=null;
            var target=Vector3.zero;
            nav.Guide(ref target,ref hint);
            Assert.AreEqual(city.marketSale.position,target);
            Assert.AreEqual("nav.Glass",hint);
            model.Add(Cargo.Glass);
            Assert.AreEqual("nav.sell",nav.Action(counter));
            city.worker.position=target;
            nav.Guide(ref target,ref hint);
            Assert.IsNull(nav.Selected);
        }

        [Test]
        public void PressRouteChoosesOutputForAvailableGoodsAndRespectsCancellation()
        {
            park.Capture().running=true;
            var p=city.config.playground;
            yard.State.paid=p.pressCost;
            yard.State.bales=1;
            var nav=Navigation();
            var press=System.Array.Find(nav.Places,place=>place.Id==Stop.Press);
            nav.Choose(press);
            var target=Vector3.zero;
            string hint=null;
            nav.Guide(ref target,ref hint);
            Assert.AreEqual(p.origin+p.output,target);
            Assert.AreEqual("nav.take",nav.Action(press));
            Assert.False(model.CanPickUp(Cargo.Cardboard));
            Assert.False(model.CanTakeProduct(Stop.Sorter,Cargo.SortedGlass));
            Assert.True(model.CanTakeProduct(Stop.Press,Cargo.Bale));
            nav.Choose(null);
            Assert.IsNull(nav.Selected);
            Assert.True(model.CanPickUp(Cargo.Cardboard));
            Assert.True(model.CanTakeProduct(Stop.Sorter,Cargo.SortedGlass));
            model.Add(Cargo.Cardboard);
            Assert.AreEqual(p.origin+p.intake,nav.Interaction(press));
            Assert.AreEqual("nav.press",nav.Action(press));
        }

        [Test]
        [TestCase(Cargo.Bottle, false)]
        [TestCase(Cargo.Bottle, true)]
        [TestCase(Cargo.Cardboard, false)]
        public void ProductionAssistantRespectsModeAndCapacity(Cargo kind,bool sell)
        {
            var c=city.config;
            var p=c.playground;
            park.Capture().running=true;
            yard.State.paid=p.pressCost;
            yard.State.hired=p.loaderCost;
            yard.State.factory.porterHired=true;
            yard.State.mode=sell ? PlasticMode.Sell : PlasticMode.Produce;
            yard.Refresh();
            int capacity=model.Line.Recipe.inputCapacity;
            model.Line.Restore(capacity-1,0,0);
            city.helper.position=p.origin+p.intake;
            var driver=new AssistantDriver(city.helper,new View(),field,model,city.sale,null,yard,city.crusher);
            int amount=Mathf.Min(2,model.HelperSlots);
            driver.Restore(true,amount,0,kind);
            for(int i=0;i<500 && driver.Load>0;i++) driver.Tick(.1f);
            Assert.Zero(driver.Load);
            Assert.AreEqual(kind==Cargo.Cardboard?amount:0,yard.State.boxes);
            int processed=kind==Cargo.Bottle && !sell ? 1 : 0;
            Assert.AreEqual(capacity-1+processed,model.Line.Input);
            Assert.AreEqual(kind==Cargo.Bottle ? (amount-processed)*model.Price(kind,Kiosk.Residential) : 0,model.Cash);
        }

        [Test]
        public void DevelopmentRequiresFacilitiesAndProgressAndPersistsBonuses()
        {
            var s=yard.State;
            var plan=city.config.development;
            var dev=s.development;
            model.ContractIncome(plan.first*3+plan.second+plan.third);
            Assert.False(dev.Buy(Investment.Crusher,s,model));
            s.factory.delivery.completed=1;
            Assert.True(dev.Buy(Investment.Crusher,s,model));
            Assert.False(dev.Buy(Investment.Crusher,s,model));
            Assert.False(dev.Buy(Investment.Garden,s,model));
            s.projects.garden=city.config.projects.gardenCost;
            int before=model.DeliveryPrice;
            Assert.True(dev.Buy(Investment.Garden,s,model));
            Assert.Greater(model.DeliveryPrice,before);
            s.hired=city.config.playground.loaderCost;
            Assert.True(dev.Buy(Investment.Loaders,s,model));
            s.salvageOpen=true;
            Assert.True(dev.Buy(Investment.Crusher,s,model));
            s.airportRestored=true;
            Assert.True(dev.Buy(Investment.Crusher,s,model));
            Assert.Zero(model.Cash);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(s)));
            Assert.AreEqual(1+3*plan.productionPercent/100f,model.Rate(Investment.Crusher),.001f);
            Assert.Greater(model.Rate(Investment.Loaders),1);
            Assert.AreEqual("dev.max",model.Development.Lock(Investment.Crusher,yard.State,model));
        }

        [TestCase(true,false)]
        [TestCase(false,false)]
        [TestCase(false,true)]
        public void StorePanelActionsFitLandscape(bool paymentsEnabled,bool boosters)
        {
            string name=boosters?"boosters":paymentsEnabled?"store-check":"store-off";
            RenderMenu(name,(ui,parent,play,cam)=>{
                var store=new StoreService(model,new Payments(paymentsEnabled?new EditorPayments():new DisabledPayments(),yard,null));
                var text=new GameText(city.config,new PlayerPrefsStorage());
                model.ContractIncome(2480);
                var menus=new HudMenus(store,null,ui,parent,play,cam,model,null,text,yard,null,null,upkeep,null,null,null);
                if(boosters) menus.Boosters(); else menus.Store();
                Canvas.ForceUpdateCanvases();
                Assert.AreEqual(boosters || paymentsEnabled?4:1,parent.GetComponentsInChildren<UnityEngine.UI.Button>().Length);
                var card=parent.Find(boosters?"Overlay/Boosters":"Overlay/Store") as RectTransform;
                Assert.LessOrEqual(card.rect.width*card.localScale.x,parent.rect.width);
            });
        }

        [TestCase("requests",true)]
        [TestCase("rewards",true)]
        [TestCase("settings",true)]
        [TestCase("requests",false)]
        [TestCase("rewards",false)]
        [TestCase("settings",false)]
        public void EditorShowsDoubleAndAdRemovalWithoutProviders(string menu,bool available)
        {
            var previous=model.Config.ads.interstitials;
            try{
                model.Config.ads.interstitials=available;
                park.Capture().running=true;
                model.Boosts.Tick(model.Config.ads.firstSeconds);
                var s=yard.State;
                s.airportRestored=true;
                s.rewards.cars=s.rewards.requests=s.rewards.flights=s.rewards.trips=20;
                for(int i=0;i<DistrictRequests.Areas;i++){
                    s.requests.Issue(i,plan.requests,false,0);
                    var job=s.requests.slots[i];
                    job.progress=job.goal;
                }
                using var ads=new AdService(available?new VideoStub():new DisabledAds("None"),model,park,null);
                var store=new StoreService(model,new Payments(available?new EditorPayments():new DisabledPayments(),yard,null),ads);
                var text=new GameText(city.config,new PlayerPrefsStorage());
                RenderMenu(menu+(available?"-ads":"-none"),(ui,parent,play,cam)=>{
                    var menus=new HudMenus(store,null,ui,parent,play,cam,model,play,text,yard,null,null,upkeep,null,null,null);
                    if(menu=="requests") menus.Requests();
                    else if(menu=="settings") menus.Settings();
                    else menus.Rewards();
                    var labels=parent.GetComponentsInChildren<UnityEngine.UI.Text>();
                    int offers=System.Array.FindAll(labels,l=>l.text.Contains("×2") || l.text=="TEST · "+text["ads.remove"]).Length;
                    Assert.AreEqual(menu=="requests"?7:menu=="settings"?1:2,offers);
                    if(menu=="settings" && !available){
                        var cash=model.Cash;
                        var remove=System.Array.Find(labels,l=>l.text=="TEST · "+text["ads.remove"]);
                        remove.GetComponentInParent<UnityEngine.UI.Button>().onClick.Invoke();
                        Assert.True(store.State.noInterstitials);
                        Assert.AreEqual(cash,model.Cash);
                        Assert.True(menus.OffersDouble(ClaimVideo.Daily));
                        Assert.False(remove.gameObject.activeInHierarchy);
                        Assert.True(System.Array.Exists(parent.GetComponentsInChildren<UnityEngine.UI.Text>(),l=>l.text==text["ads.removed"]));
                    }
                });
            }finally{model.Config.ads.interstitials=previous;}
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FrameAndFlightWaitForClaim(bool frame)
        {
            var session=PrepareScrapyard();
            var s=yard.State;
            city.airParts=new GameObject[6];
            s.aircraftContract=true;
            s.planeMask=63;
            s.agreedFlightReward=3100;
            s.scrapStep=5;
            Assert.False(session.ClaimFlight());
            s.scrapStep=0;
            s.airFreightMask=1;
            Assert.False(session.ClaimFlight());
            s.airFreightMask=0;
            Assert.True(session.FlightReady);
            using var ads=new AdService(new DisabledAds("None"),model,park,null);
            var store=new StoreService(model,new Payments(new DisabledPayments(),yard,null),ads);
            var text=new GameText(city.config,new PlayerPrefsStorage());
            if(frame) s.unclaimedFrame=city.config.salvage.frameReward;
            RenderMenu(frame?"frame-payment":"hangar-payment",(ui,parent,play,cam)=>{
                var menus=new HudMenus(store,null,ui,parent,play,cam,model,play,text,yard,null,null,upkeep,null,null,session);
                menus.SalvageReward();
                var labels=parent.GetComponentsInChildren<UnityEngine.UI.Text>();
                string caption=frame ? text.Format("ads.frame",s.unclaimedFrame) : text.Format("ads.contract",3100);
                Assert.True(System.Array.Exists(labels,l=>l.text==caption));
            });
            int expected=3100+s.unclaimedFrame;
            if(frame) Assert.True(session.ClaimFrame());
            Assert.True(session.ClaimFlight());
            Assert.AreEqual(expected,model.Cash);
            Assert.False(session.RewardPending);
        }

        [Test]
        public void BackhaulOffersBothAmountsAndPaysOnlyOnce()
        {
            using var ads=new AdService(new DisabledAds("None"),model,park,null);
            var store=new StoreService(model,new Payments(new DisabledPayments(),yard,null),ads);
            var text=new GameText(city.config,new PlayerPrefsStorage());
            city.deliveryVan=Point(20);
            var factory=new FactorySession(upkeep,city,city.config.factory,model,yard,park,market,null);
            var delivery=new DeliverySession(city,null,model,factory,yard,null,null,city.config.delivery);
            var trip=delivery.State;
            int amount=trip.unclaimedBackhaul=city.config.delivery.bonus;
            trip.completed=1;
            RenderMenu("backhaul",(ui,parent,play,cam)=>{
                var menus=new HudMenus(store,null,ui,parent,play,cam,model,play,text,yard,factory,delivery,upkeep,null,null,null);
                menus.BackhaulReward();
                var labels=parent.GetComponentsInChildren<UnityEngine.UI.Text>();
                Assert.True(System.Array.Exists(labels,l=>l.text==text.Format("jobs.claim",amount)));
                Assert.True(System.Array.Exists(labels,l=>l.text=="TEST ×2 · "+text.Format("cash",2*amount)));
            });
            int cash=model.Cash;
            bool Claim()=>trip.ClaimBackhaul(1,model);
            Assert.True(ads.PreviewDouble(ClaimVideo.Backhaul,amount,Claim));
            Assert.False(ads.PreviewDouble(ClaimVideo.Backhaul,amount,Claim));
            Assert.AreEqual(cash+2*amount,model.Cash);
        }

        [Test]
        public void CarouselSignShowsEachRemainingRequirement()
        {
            var text=new GameText(city.config,new PlayerPrefsStorage());
            RenderMenu("carousel-status",(ui,parent,play,cam)=>{
                for(int i=0;i<3;i++){
                    var panel=ui.Icon(parent,UiId.RecipeSigns_Signs,x:(i-1)*220,height:110).rectTransform;
                    var sign=new CarouselSign(ui,panel,text);
                    sign.Draw(2,5,0);
                    if(i>0) sign.Draw(5,5,i==1?3:0);
                    var labels=panel.GetComponentsInChildren<UnityEngine.UI.Text>();
                    string status=i==0 ? text.Format("yard.blocksLeft",3) :
                        i==1 ? text.Format("yard.boxesLeft",3) : text["yard.running"];
                    Assert.True(System.Array.Exists(labels,l=>l.text==status));
                    Assert.True(System.Array.Exists(labels,l=>l.text==text.Format("yard.repair",i==0?2:5,5)));
                }
            });
        }

        void RenderMenu(string name,System.Action<HudFactory,RectTransform,RectTransform,Camera> draw)
        {
            var cam=root.AddComponent<Camera>();
            var rt=RenderTexture.GetTemporary(960,640,24);
            var previous=RenderTexture.active;
            var image=new Texture2D(960,640,TextureFormat.RGB24,false);
            try{
                cam.targetTexture=rt;
                var canvas=new GameObject("Store preview",typeof(Canvas)).GetComponent<Canvas>();
                canvas.transform.SetParent(root.transform,false);
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=cam;
                canvas.planeDistance=1;
                using var ui=new HudFactory(new YardAudio());
                var parent=(RectTransform)canvas.transform;
                var play=TestPanel(parent,"Play",100,100);
                Canvas.ForceUpdateCanvases();
                draw(ui,parent,play,cam);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,960,640),0,0);
                image.Apply();
                System.IO.File.WriteAllBytes("Temp/"+name+".png",image.EncodeToPNG());
            } finally {
                cam.targetTexture=null;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(image);
            }
        }

        [Test]
        public void AdRewardRequiresConfirmedCurrentVideo()
        {
            park.Capture().running=true;
            var fake=new VideoStub();
            using var ads=new AdService(fake,model,park,null);
            Assert.False(ads.CanWalk);
            model.Boosts.Tick(model.Config.ads.firstSeconds);
            Assert.True(ads.CanWalk);
            int calls=0;
            ads.WalkVideo(_=>calls++);
            var old=fake.complete;
            Assert.False(ads.CanWalk);
            old(AdResult.Closed);
            Assert.Zero(model.Boosts.walk);
            Assert.False(ads.CanWalk);
            model.Boosts.Tick(model.Config.ads.cooldownSeconds);
            ads.WalkVideo(_=>calls++);
            old(AdResult.Rewarded);
            Assert.Zero(model.Boosts.walk);
            fake.complete(AdResult.Rewarded);
            fake.complete(AdResult.Rewarded);
            Assert.AreEqual(2,calls);
            Assert.AreEqual(model.Config.ads.rewardSeconds,model.Boosts.walk);
        }

        sealed class VideoStub : IAdAdapter
        {
            public System.Action<AdResult> complete;
            public string Provider=>"fake";
            public bool SupportsInterstitials=>true;
            public bool ready=true;
            public string last;
            public bool Ready(AdFormat format,string placement)=>ready;
            public void Show(AdFormat format,string placement,System.Action<AdResult> done){
                last=placement;
                complete=done;
            }
        }

        [Test]
        public void DisabledBreakFlagsSuppressEachPlacement()
        {
            var fake=new VideoStub();
            using var ads=new AdService(fake,model,park,null);
            var store=new StoreService(model,new Payments(new DisabledPayments(),yard,null),ads);
            var config=model.Config.ads;
            var previous=config.breaks;
            try{
                config.breaks=new InterstitialPlan {
                    delivery=false, airport=false, frame=false, district=false, project=false, shop=false
                };
                var policy=new InterstitialPolicy(store,model.Config);
                park.Capture().running=true;
                store.State.Tick(config.breaks.firstSeconds);
                foreach(AdBreak point in System.Enum.GetValues(typeof(AdBreak))) policy.AtBreak(point);
                Assert.IsNull(fake.last);
                config.breaks.shop=true;
                policy.AtBreak(AdBreak.Shop);
                Assert.AreEqual("after_shop",fake.last);
                fake.complete(AdResult.Closed);
            }finally{config.breaks=previous;}
        }

        [Test]
        public void InterstitialBreaksRespectTimingAndNeverQueueOrFollowDeclinedVideo()
        {
            var fake=new VideoStub();
            using var ads=new AdService(fake,model,park,null);
            var store=new StoreService(model,new Payments(new DisabledPayments(),yard,null),ads);
            var policy=new InterstitialPolicy(store,model.Config);
            var p=model.Config.ads.breaks;
            var state=model.Boosts;
            park.Capture().running=true;
            policy.AtBreak(AdBreak.Project);
            Assert.False(ads.Busy);
            state.Tick(p.firstSeconds);
            fake.ready=false;
            policy.AtBreak(AdBreak.District);
            fake.ready=true;
            state.Tick(1);
            Assert.IsNull(fake.last);
            foreach(var kind in new[]{ClaimVideo.Backhaul,ClaimVideo.Airport,ClaimVideo.Frame})
                Assert.AreEqual(AdBreak.None,InterstitialPolicy.AfterClaim(kind,true));
            Assert.AreEqual(AdBreak.None,InterstitialPolicy.AfterClaim(ClaimVideo.Daily,false));
            policy.AtBreak(InterstitialPolicy.AfterClaim(ClaimVideo.Frame,false));
            Assert.AreEqual("after_frame",fake.last);
            fake.complete(AdResult.Closed);
            state.Tick(p.intervalSeconds-1);
            policy.AtBreak(AdBreak.Shop);
            Assert.False(ads.Busy);
            state.Tick(1);
            policy.AtBreak(AdBreak.Project);
            Assert.AreEqual("after_project",fake.last);
            fake.complete(AdResult.Closed);
            Assert.True(ads.CanDouble(ClaimVideo.Daily));
            ads.Double(ClaimVideo.Daily,1,()=>true,_=>{});
            fake.complete(AdResult.Rewarded);
            Assert.AreEqual(p.afterVideoSeconds,state.interstitialCooldown);
            Assert.True(store.Grant(store.Plan.purseId));
            Assert.AreEqual(p.afterPurchaseSeconds,JsonUtility.FromJson<BoostState>(JsonUtility.ToJson(state)).interstitialCooldown);
            state.Tick(p.afterPurchaseSeconds-1);
            policy.AtBreak(AdBreak.Airport);
            Assert.False(ads.Busy);
            state.Tick(1);
            policy.AtBreak(AdBreak.Delivery);
            Assert.AreEqual("after_delivery",fake.last);
            fake.complete(AdResult.Unavailable);
            Assert.Zero(state.interstitialCooldown);
            Assert.True(store.Grant(store.Plan.removeAdsId));
            state.Tick(p.afterPurchaseSeconds);
            policy.AtBreak(AdBreak.District);
            Assert.False(ads.Busy);
        }

        [Test]
        public void EditorDoubleSkipsSdkAndTimersButConsumesRewardOnlyOnce()
        {
            using var ads=new AdService(new DisabledAds("None"),model,park,null);
            var s=yard.State;
            s.requests.Issue(6,plan.requests,false,0);
            s.requests.Record(RequestKind.Flight);
            bool Claim()=>s.ClaimRequest(6,model,100);
            int payout=s.requests.slots[6].reward;
            Assert.False(ads.CanDouble(ClaimVideo.Request));
            Assert.True(ads.PreviewDouble(ClaimVideo.Request,payout,Claim));
            Assert.False(ads.PreviewDouble(ClaimVideo.Request,payout,Claim));
            Assert.AreEqual(2*payout,model.Cash);
            Assert.False(ads.Busy);
        }

        [Test]
        public void ClaimVideoOnlyDoublesConfirmedUnclaimedRewards()
        {
            park.Capture().running=true;
            model.Boosts.Tick(model.Config.ads.firstSeconds);
            var fake=new VideoStub();
            using var ads=new AdService(fake,model,park,null);
            var s=yard.State;
            var p=model.Config.rewards;
            bool Daily()=>s.rewards.ClaimDay(model,100000);
            ads.Double(ClaimVideo.Daily,p.day1,Daily,_=>{});
            fake.complete(AdResult.Closed);
            Assert.Zero(model.Cash);
            Assert.True(s.rewards.DailyReady(model,100000));
            ads.Double(ClaimVideo.Daily,p.day1,Daily,_=>{});
            fake.complete(AdResult.Rewarded);
            fake.complete(AdResult.Rewarded);
            Assert.AreEqual(2*p.day1,model.Cash);
            Assert.Zero(model.Boosts.walk);
            Assert.False(Daily());
            model.Boosts.Tick(model.Config.ads.claimCooldownSeconds);
            ads.Double(ClaimVideo.Daily,p.day1,Daily,_=>{});
            fake.complete(AdResult.Rewarded);
            Assert.AreEqual(2*p.day1,model.Cash);
            s.airportRestored=true;
            s.requests.Issue(6,plan.requests,false,0);
            s.requests.Record(RequestKind.Flight);
            ads.Double(ClaimVideo.Request,plan.requests.flight.reward,()=>s.ClaimRequest(6,model,10),_=>{});
            fake.complete(AdResult.Rewarded);
            Assert.AreEqual(1,s.rewards.requests);
            Assert.AreEqual(2*(p.day1+plan.requests.flight.reward),model.Cash);
            Assert.False(s.ClaimRequest(6,model,11));
        }

        [Test]
        public void RemovalPersistsAndStillAllowsVoluntaryVideo()
        {
            park.Capture().running=true;
            var fake=new VideoStub();
            var previous=model.Config.ads.interstitials;
            using var ads=new AdService(fake,model,park,null);
            try{
                model.Config.ads.interstitials=true;
                var payments=new Payments(new EditorPayments(),yard,null);
                var store=new StoreService(model,payments,ads);
                model.Boosts.Tick(model.Config.ads.firstSeconds);
                Assert.True(ads.InterstitialsEnabled);
                payments.Buy(store.Plan.removeAdsId,store,result=>Assert.AreEqual(PurchaseResult.Granted,result));
                yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
                Assert.True(store.State.noInterstitials);
                Assert.False(ads.InterstitialsEnabled);
                ads.Interstitial("test",r=>Assert.AreEqual(AdResult.Unavailable,r));
                Assert.IsNull(fake.complete);
                Assert.True(ads.CanDouble(ClaimVideo.Daily));
                Assert.True(ads.CanWalk);
                Assert.Zero(model.Cash);
            }finally{model.Config.ads.interstitials=previous;}
        }

        [Test]
        public void StoreUsesActiveTimeAndGrantsStarterOnlyOnce()
        {
            var store=new StoreService(model,null);
            Assert.False(store.BuyBoost(1));
            model.ContractIncome(store.Plan.plantCost);
            Assert.True(store.BuyBoost(1));
            Assert.Zero(model.Cash);
            Assert.AreEqual(store.Plan.plant,model.PlantSpeed);
            store.State.Tick(10);
            Assert.True(store.Grant(store.Plan.starterId));
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            Assert.False(store.Grant(store.Plan.starterId));
            Assert.AreEqual(store.Plan.starter,model.Cash);
            Assert.AreEqual(2*store.Plan.seconds-10,store.State.plant);
            store.State.Tick(2*store.Plan.seconds);
            Assert.AreEqual(1,model.PlantSpeed);
            var panel=Resources.Load<UiTheme>("UiTheme").templates.Single(t=>t.key==UiId.HudMenus_ShowOffers_Panel);
            Assert.IsNotNull(panel.GetComponent<UnityEngine.UI.Image>().sprite);
        }

        [Test]
        public void PaymentReceiptsSurviveReloadAndUnsupportedStoresStayDisabled()
        {
            var inventory=new Inventory();
            var payment=new Payments(new DisabledPayments(),yard,null);
            payment.Buy("sku",inventory,status=>Assert.AreEqual(PurchaseResult.Unavailable,status));
            Assert.Zero(inventory.count);
            var receipt=new Receipt("sku","order");
            Assert.AreEqual(PurchaseResult.Granted,payment.Apply(receipt,inventory));
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            Assert.AreEqual(PurchaseResult.Duplicate,payment.Apply(receipt,inventory));
            Assert.AreEqual(PurchaseResult.Failed,payment.Apply(default,inventory));
            Assert.AreEqual(1,inventory.count);
        }

        sealed class Inventory : IPurchaseInventory
        {
            public int count;
            public bool Grant(string id){count++;return true;}
        }

        [Test]
        public void DailyRewardsKeepMissedDaysAndRejectRepeatedOrEarlierDates()
        {
            const long day=86400;
            var p=city.config.rewards;
            var s=yard.State;
            s.rewards=null;
            yard.Restore(s);
            Assert.True(s.rewards.ClaimDay(model,day-1));
            Assert.AreEqual(p.day1,model.Cash);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(s)));
            var progress=yard.State.rewards;
            Assert.False(progress.ClaimDay(model,day-1));
            Assert.True(progress.ClaimDay(model,day));
            Assert.False(progress.ClaimDay(model,day-2));
            Assert.True(progress.ClaimDay(model,day*10));
            Assert.AreEqual(p.day1+p.day2+p.day3,model.Cash);
            for(int i=3;i<CityRewards.Days;i++) Assert.True(progress.ClaimDay(model,(i+8)*day));
            Assert.Zero(progress.day);
            Assert.False(progress.ClaimDay(model,progress.nextDay-1));
            Assert.True(progress.ClaimDay(model,progress.nextDay));
            Assert.AreEqual(1,progress.day);
            model.Restore(new ShiftSnapshot {street=new bool[40],next=Upgrade.Park});
            Assert.False(progress.ClaimDay(model,progress.nextDay));
        }

        [Test]
        public void RanksRequireRestorationAndCarryOverExtraWork()
        {
            var s=yard.State;
            s.FinishCar();
            Assert.Zero(s.rewards.cars);
            s.airportRestored=true;
            int expected=0;
            s.FinishCar();
            for(int i=0;i<4;i++){
                var terms=city.config.rewards.Terms(i);
                var r=s.rewards;
                for(int j=0;j<terms.cars;j++) s.FinishCar();
                r.trips+=terms.trips;
                r.flights+=terms.flights;
                Assert.False(r.ClaimRank(model,true));
                r.requests+=terms.requests;
                Assert.False(r.ClaimRank(model,false));
                Assert.True(r.ClaimRank(model,true));
                expected+=terms.payout;
                Assert.AreEqual(expected,model.Cash);
                yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(s)));
                s=yard.State;
                Assert.AreEqual(1,s.rewards.cars);
                Assert.AreEqual(i+1,s.rewards.rank);
                Assert.False(s.rewards.ClaimRank(model,true));
            }
        }

        [Test]
        public void RequestsStartFromZeroAndRotateOnlyAfterClaimAndCooldown()
        {
            var c=city.config;
            var p=c.residents.requests;
            var old=yard.State;
            old.requests=null;
            old.bales=20;
            yard.Restore(old);
            var jobs=upkeep.Requests;
            jobs.Record(RequestKind.Bales,20);
            Assert.False(jobs.HasReward);
            Assert.True(jobs.Issue(2,p,false,100));
            Assert.Zero(jobs.slots[2].progress);
            Assert.False(jobs.Claim(2,model,100));
            yard.State.boxes=p.bales.goal*c.playground.inputPerUnit;
            yard.State.Tick(c.playground,100);
            Assert.True(jobs.HasReward);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            yard.State.airportRestored=true;
            Assert.True(yard.State.ClaimRequest(2,model,120));
            Assert.AreEqual(p.bales.reward,model.Cash);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            jobs=upkeep.Requests;
            Assert.False(yard.State.ClaimRequest(2,model,121));
            Assert.AreEqual(1,yard.State.rewards.requests);
            Assert.False(jobs.Issue(2,p,true,119+p.cooldownSeconds));
            Assert.True(jobs.Issue(2,p,true,120+p.cooldownSeconds));
            Assert.AreEqual(RequestKind.Blocks,jobs.slots[2].kind);
            Assert.Zero(jobs.slots[2].progress);
            Assert.AreEqual(p.bales.reward,model.Cash);
        }

        [Test]
        public void RequestsRespectDistrictGatesAndCrewPickups()
        {
            var jobs=upkeep.Requests;
            upkeep.RefreshRequests(100);
            Assert.IsNotNull(jobs.slots[0]);
            Assert.IsNull(jobs.slots[5]);
            Assert.IsNull(jobs.slots[6]);
            yard.State.salvageOpen=true;
            yard.State.airportOpen=true;
            upkeep.RefreshRequests(101);
            Assert.AreEqual(RequestKind.Cars,jobs.slots[5].kind);
            Assert.IsNull(jobs.slots[6]);
            yard.State.airportRestored=true;
            upkeep.RefreshRequests(102);
            Assert.AreEqual(RequestKind.Flight,jobs.slots[6].kind);
            var item=upkeep.NearestGround(0,Vector3.zero,float.PositiveInfinity,null);
            Assert.IsNotNull(item);
            Assert.True(upkeep.TakeGround(0,item));
            Assert.False(upkeep.TakeGround(0,item));
            Assert.AreEqual(1,jobs.slots[0].progress);
        }

        [Test]
        public void PorterResumesBlocksLoadsOnlyAcceptedOrderAndSellsBales()
        {
            var c=city.config;
            var p=c.factory;
            park.Capture().running=true;
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed=c.playground.seats;
            yard.State.paid=c.playground.pressCost;
            yard.State.factory.moldPaid=p.moldCost;
            yard.Refresh();
            var porter=new ProductionPorter(yard,model,root.transform);
            Assert.False(porter.Hire());
            model.ContractIncome(p.porterCost);
            Assert.True(porter.Hire());
            Assert.False(porter.Hire());
            yard.State.blocks=c.delivery.crates*p.blocksPerCrate;
            porter.Tick(.1f);
            Assert.Zero(yard.State.factory.porterCount);
            yard.State.factory.delivery.Accept(c.delivery,false);
            for(int i=0;i<50 && yard.State.factory.porterCount==0;i++) porter.Tick(.1f);
            Assert.Greater(yard.State.factory.Carried(Cargo.Block),0);
            Assert.Zero(yard.State.MissingPlastic(c.playground,model));
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            porter.Refresh();
            yard.State.bales=2;
            for(int i=0;i<2000;i++){
                porter.Tick(.1f);
                yard.State.factory.Advance(p,.1f);
            }
            var s=yard.State.factory;
            Assert.AreEqual(c.delivery.crates,s.delivery.loaded);
            Assert.AreEqual(Trip.Loading,s.delivery.phase);
            Assert.Zero(s.blocks+s.crates+s.porterCount+yard.State.bales+yard.State.blocks);
            Assert.AreEqual(2*c.trade.bale,model.Cash);
        }

        [Test]
        public void PorterReturnsExcessWhenPlayerLoadsLastCrate()
        {
            var c=city.config;
            park.Capture().running=true;
            var s=yard.State.factory;
            s.porterHired=true;
            s.porterCargo=Cargo.Crate;
            s.porterCount=1;
            s.porterPosition=c.delivery.boarding;
            s.delivery.phase=Trip.Loading;
            s.delivery.loaded=c.delivery.crates;
            var porter=new ProductionPorter(yard,model,root.transform);
            porter.Tick(.1f);
            Assert.AreEqual(1,s.crates);
            Assert.Zero(s.porterCount);
            Assert.AreEqual(c.delivery.crates,s.delivery.loaded);
        }

        [Test]
        public void FullSorterDispatchesGlassAndResumesMarketTripOnce()
        {
            park.Capture().running=true;
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed=city.config.playground.seats;
            market.Restore(new[]{int.MaxValue});
            city.marketSale=Point(0);
            city.marketSale.position=new Vector3(-9,0,city.config.marketTarget);
            var p=city.config.factory;
            var s=yard.State.factory;
            s.sortingPaid=p.sortingCost;
            s.workerPaid=p.workerCost;
            s.sorted=p.SortedCapacity;
            s.glass=p.capacity;
            model.MarketOpen=true;
            var factory=new FactorySession(upkeep,city,p,model,yard,park,market,new YardAudio());
            for(int i=0;i<500 && s.saleLeg!=2;i++) factory.Tick(.25f);
            Assert.AreEqual(2,s.saleLeg);
            int batch=Mathf.Min(p.dispatchBatch,p.carryLimit);
            Assert.AreEqual(batch,s.sortedTransit);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            model.MarketOpen=true;
            factory.Refresh();
            for(int i=0;i<200 && factory.State.saleLeg!=0;i++) factory.Tick(.25f);
            Assert.Zero(factory.State.sortedTransit);
            Assert.AreEqual(batch*city.config.trade.sortedGlass,model.Cash);
        }

        [Test]
        public void BrokenMolderUsesRepairSiteAndTruckOverridesWalkingRoute()
        {
            park.Capture().running=true;
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed=city.config.playground.seats;
            market.Restore(new[]{int.MaxValue});
            yard.State.factory.moldPaid=city.config.factory.moldCost;
            var nav=Navigation();
            var mold=System.Array.Find(nav.Places,p=>p.Id==Stop.Molder);
            nav.Choose(mold);
            model.Residents.districts[4].broken=true;
            var target=Vector3.zero;
            string hint=null;
            nav.Guide(ref target,ref hint);
            Assert.AreEqual(upkeep.Site(4),target);
            Assert.AreEqual("civic.fix4",hint);
            yard.State.factory.delivery.phase=Trip.Outbound;
            nav.Guide(ref target,ref hint);
            Assert.IsNull(nav.Selected);
        }

        [Test]
        public void DamagedFestivalPreservesTripsAndRequiresItsOwnRepair()
        {
            model.AdvanceProduction(plan.tutorialSeconds);
            park.Capture().running=true;
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed=city.config.playground.seats;
            market.Restore(new[]{int.MaxValue});
            var trip=yard.State.factory.delivery;
            trip.completed=1;
            yard.State.projects.festivalEnd=3;
            var d=model.Residents.districts[3];
            d.litter=(1<<plan.litterSlots)-1;
            d.anger=100;
            upkeep.Tick(1,false,null,field);
            Assert.True(d.AmenityDown);
            Assert.True(model.Operational(3));
            trip.phase=Trip.Unloading;
            upkeep.Tick(plan.repairSeconds,true,null,field);
            Assert.True(d.AmenityDown);
            trip.phase=Trip.Returning;
            trip.waypoint=0;
            trip.position=city.config.delivery.Point(0);
            trip.Arrive(city.config.delivery,yard.State,model);
            Assert.AreEqual(2,yard.State.projects.Remaining(trip.completed));
            city.worker.position=upkeep.Site(3);
            upkeep.Tick(plan.repairSeconds,false,null,field);
            Assert.False(d.broken);
            Assert.True(upkeep.Bonus(3));
            trip.completed=yard.State.projects.festivalEnd;
            Assert.False(upkeep.Bonus(3));
        }

        [Test]
        public void TrendChangesAsSoonAsLitterIsRemoved()
        {
            model.AdvanceProduction(plan.tutorialSeconds);
            var d=model.Residents.districts[0];
            d.anger=90;
            d.litter=(1<<plan.litterSlots)-1;
            Assert.AreEqual(1,upkeep.Trend(0));
            d.Sweep(-1);
            Assert.AreEqual(-1,upkeep.Trend(0));
            Assert.AreEqual(90,d.anger);
            Assert.Zero(upkeep.Trend(4));
            d.anger=0;
            Assert.Zero(upkeep.Trend(0));
        }

        [Test]
        public void IncidentForecastMatchesActualTargetAndPrice()
        {
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed=city.config.playground.seats;
            park.Capture().running=true;
            var d=model.Residents.districts[2];
            d.litter=(1<<plan.litterSlots)-1;
            d.anger=plan.warning;
            Assert.AreEqual(DistrictAlerts.Stage.Risk,DistrictAlerts.StageOf(d,plan));
            Assert.AreEqual(5,upkeep.RiskTarget(2));
            int price=upkeep.RebuildCost(2);
            d.anger=plan.critical;
            model.Residents.Advance(plan,3,.1f,amenities:1<<2);
            Assert.AreEqual(5,upkeep.RiskTarget(2));
            Assert.AreEqual(DistrictAlerts.Stage.Broken,DistrictAlerts.StageOf(d,plan));
            d.brokenSeconds=plan.smokeSeconds;
            Assert.AreEqual(DistrictAlerts.Stage.Urgent,DistrictAlerts.StageOf(d,plan));
            d.ruined=true;
            Assert.AreEqual(DistrictAlerts.Stage.Ruins,DistrictAlerts.StageOf(d,plan));
            Assert.AreEqual(price,upkeep.RepairCost(2));
            d.Repair(plan);
            Assert.AreEqual(2,upkeep.RiskTarget(2));
            Assert.AreEqual(DistrictAlerts.Stage.Safe,DistrictAlerts.StageOf(d,plan));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void VandalismWindowsShowImpactAndBothCosts(bool broken)
        {
            var cam=root.AddComponent<Camera>();
            var rt=RenderTexture.GetTemporary(960,540,24);
            var previous=RenderTexture.active;
            var image=new Texture2D(960,540,TextureFormat.RGB24,false);
            try{
                cam.targetTexture=rt;
                var canvas=new GameObject("Risk preview",typeof(Canvas)).GetComponent<Canvas>();
                canvas.transform.SetParent(root.transform,false);
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=cam;
                canvas.planeDistance=1;
                using var ui=new HudFactory(new YardAudio());
                var parent=(RectTransform)canvas.transform;
                var play=TestPanel(parent,"Play",100,100);
                var text=new GameText(city.config,new PlayerPrefsStorage());
                city.marketSale=Point(15);
                city.deliveryVan=Point(20);
                var factory=new FactorySession(upkeep,city,city.config.factory,model,yard,park,market,null);
                var delivery=new DeliverySession(city,null,model,factory,yard,null,null,city.config.delivery);
                var menus=new HudMenus(null,null,ui,parent,play,cam,model,null,text,yard,factory,delivery,upkeep,null,null,null);
                var d=model.Residents.districts[1];
                d.broken=broken;
                d.litter=(1<<plan.litterSlots)-1;
                d.anger=plan.warning;
                Canvas.ForceUpdateCanvases();
                if(broken) menus.Repair(1,true); else menus.Risk(1);
                Canvas.ForceUpdateCanvases();
                string content=string.Join(" ",System.Array.ConvertAll(canvas.GetComponentsInChildren<UnityEngine.UI.Text>(),t=>t.text));
                StringAssert.Contains(DistrictAlerts.Loss(text,1,plan),content);
                StringAssert.Contains(upkeep.RebuildCost(1).ToString(),content);
                StringAssert.Contains(upkeep.RepairCost(1).ToString(),content);
                cam.Render();
                RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,960,540),0,0);
                image.Apply();
                System.IO.File.WriteAllBytes(broken?"Temp/incident.png":"Temp/risk.png",image.EncodeToPNG());
            }finally{
                cam.targetTexture=null;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(image);
            }
        }

        [Test]
        public void RuinsCanBeRebuiltInPartsOrPaidFor()
        {
            model.AdvanceProduction(plan.tutorialSeconds);
            park.Capture().running=true;
            var d=model.Residents.districts[0];
            d.broken=d.ruined=true;
            city.worker.position=upkeep.Site(0);
            upkeep.Tick(plan.rebuildSeconds/2,false,null,field);
            city.worker.position+=Vector3.right*10;
            upkeep.Tick(1,false,null,field);
            Assert.Zero(upkeep.Work);
            Assert.AreEqual(plan.rebuildSeconds/2,d.rebuildWork);
            Assert.False(upkeep.Service(0));
            city.worker.position=upkeep.Site(0);
            upkeep.Tick(plan.rebuildSeconds/2,false,null,field);
            Assert.False(d.broken);
            Assert.Zero(d.rebuildWork);
            d.broken=d.ruined=true;
            int cost=plan.crusherCost*plan.rebuildMultiplier;
            Assert.AreEqual(cost,upkeep.RepairCost(0));
            model.ContractIncome(cost);
            Assert.True(upkeep.Service(0));
            Assert.Zero(model.Cash);
            Assert.False(d.ruined);
        }

        [Test]
        public void DamageViewRestoresProductionShell()
        {
            var factory=new FactorySession(upkeep,city,city.config.factory,model,yard,park,market,null);
            using var view=new DamageView(city,upkeep,yard,factory);
            var d=model.Residents.districts[2];
            var shell=yard.PressView.GetComponentInChildren<MeshRenderer>(true);
            d.broken=true;
            d.brokenSeconds=plan.smokeSeconds;
            view.Tick(1);
            Assert.False(shell.forceRenderingOff);
            d.ruined=true;
            view.Tick(2);
            Assert.True(shell.forceRenderingOff);
            d.Repair(plan);
            view.Tick(3);
            Assert.False(shell.forceRenderingOff);
        }

        [Test]
        public void RepairRingHasRendererAndTracksWork()
        {
            using var ui=new HudFactory(new YardAudio());
            var ring=ui.Rect(root.transform,UiId.RepairIndicator_Ring).GetComponent<RepairRing>();
            Assert.IsNotNull(ring.GetComponent<CanvasRenderer>());
            ring.SetProgress(.5f,true,false);
            Assert.AreEqual(.5f,ring.progress.fillAmount);
            Assert.AreEqual(UnityEngine.UI.Image.FillMethod.Radial360,ring.progress.fillMethod);
            Assert.AreEqual((Color)RepairRing.Amber,ring.progress.color);
            Assert.IsFalse(ring.progress.raycastTarget);
        }

        [Test]
        public void WalkingAwayCancelsRepairWithoutShowingCompletion()
        {
            model.AdvanceProduction(plan.tutorialSeconds);
            var d=model.Residents.districts[0];
            d.broken=true;
            Assert.AreEqual(0,CityPanel.Priority(upkeep,0).group);
            Assert.AreEqual((0,1,upkeep.CollapseIn(0)),CityPanel.Summary(upkeep));
            int completed=0;
            upkeep.RepairFinished+=()=>completed++;
            city.worker.position=upkeep.Site(0)+Vector3.right*(plan.repairRadius*.9f);
            upkeep.Tick(1,false,null,field);
            Assert.Greater(upkeep.Work,0);
            Assert.Greater(CityPanel.Priority(upkeep,0).group,2);
            Assert.AreEqual((0,0,-1),CityPanel.Summary(upkeep));
            Assert.Greater(upkeep.RepairDistance,plan.repairRadius*.8f);
            city.worker.position+=Vector3.right*plan.repairRadius;
            upkeep.Tick(1,false,null,field);
            Assert.Zero(upkeep.Work);
            Assert.AreEqual(1,CityPanel.Summary(upkeep).failures);
            Assert.Zero(completed);
            city.worker.position=upkeep.Site(0);
            upkeep.Tick(plan.repairSeconds,false,null,field);
            Assert.AreEqual(1,completed);
            Assert.False(d.broken);
        }

        [Test]
        public void DriverCanRepairDockDuringUnloadingWithNoMoney()
        {
            model.AdvanceProduction(plan.tutorialSeconds);
            park.Capture().running = true;
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed = city.config.playground.seats;
            market.Restore(new[]{int.MaxValue});
            Assert.AreEqual(4,upkeep.Open);
            var dock = model.Residents.districts[3];
            dock.broken = true;
            yard.State.factory.delivery.phase = Trip.Outbound;
            upkeep.Tick(plan.repairSeconds,true,null,field);
            Assert.True(dock.broken);
            yard.State.factory.delivery.phase = Trip.Unloading;
            upkeep.Tick(plan.repairSeconds/2,true,null,field);
            Assert.True(dock.broken);
            upkeep.Tick(plan.repairSeconds/2,true,null,field);
            Assert.False(dock.broken);
            Assert.Zero(model.Cash);
        }

        [Test]
        public void FoldedCardboardSurvivesReloadAndPaysPerBox()
        {
            var c=city.config;
            Assert.AreEqual(c.backpackCapacity,model.CardboardCapacity);
            park.Capture().running=true;
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed=c.playground.seats;
            yard.Refresh();
            int total=c.backpackCapacity*c.playground.boxesPerSlot;
            for(int i=0;i<total;i++) model.Add(Cargo.Cardboard);
            Assert.True(model.Full);
            Assert.AreEqual(c.backpackCapacity,model.VisibleLoad);
            var data=model.Capture();
            data.street=new bool[city.plastic.Length];
            data.workshop=yard.State;
            data.park=park.Capture();
            data=JsonUtility.FromJson<ShiftSnapshot>(JsonUtility.ToJson(data));
            Assert.True(model.Compatible(data));
            model.Restore(data);
            park.Restore(data.park);
            yard.Restore(data.workshop);
            Assert.AreEqual(total,model.Count);
            Assert.AreEqual(total,model.Capacity);
            data.cargo=Cargo.Bottle;
            Assert.False(model.Compatible(data));
            for(int i=0;i<total;i++) model.Sell(false,Kiosk.Playground);
            Assert.AreEqual(total*c.trade.cardboard,model.Cash);
            Assert.AreEqual(c.backpackCapacity,model.Capacity);
        }

        [Test]
        public void NoCashCanRepairPressAndEarnFromRenewableStock()
        {
            model.AdvanceProduction(plan.tutorialSeconds);
            park.Capture().running=true;
            var p=city.config.playground;
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed=p.seats;
            yard.State.paid=p.pressCost;
            yard.Refresh();
            model.Residents.districts[2].broken=true;
            Assert.Zero(model.Cash);
            Assert.False(upkeep.Service(2));
            city.worker.position=upkeep.Site(2);
            upkeep.Tick(plan.repairSeconds,false,null,field);
            Assert.True(model.Operational(2));
            city.worker.position=p.origin+p.supply;
            yard.Tick(p.refill);
            for(int i=1;i<p.inputPerUnit;i++) yard.Tick(city.config.pickupInterval);
            Assert.AreEqual(p.inputPerUnit,model.Count);
            city.worker.position=p.origin+p.intake;
            for(int i=0;i<p.inputPerUnit;i++) yard.Tick(city.config.pickupInterval);
            city.worker.position=p.origin+p.output;
            yard.Tick(p.pressSeconds);
            Assert.AreEqual(Cargo.Bale,model.Load);
            city.worker.position=p.origin+p.sale;
            yard.Tick(city.config.pickupInterval);
            Assert.AreEqual(city.config.trade.bale,model.Cash);
        }

        [Test]
        public void DamageStopsProductionUntilRepaired()
        {
            var districts = model.Residents.districts;
            foreach (var d in districts) d.broken = true;
            model.Line.Restore(1,0,.5f);
            model.Add(Cargo.Bottle);
            Assert.False(model.Deposit());
            park.Capture().running = true;
            park.Capture().refill = 1;
            yard.State.paid = city.config.playground.pressCost;
            yard.State.boxes = city.config.playground.inputPerUnit;
            model.AdvanceProduction(60);
            park.Refill(60);
            yard.Tick(60);
            Assert.AreEqual(.5f,model.Line.Progress);
            Assert.Zero(park.Capture().glass);
            Assert.Zero(yard.State.bales);
            foreach (var d in districts) d.Repair(plan);
            model.AdvanceProduction(60);
            park.Refill(60);
            yard.Tick(60);
            Assert.AreEqual(1,model.Line.Output);
            Assert.Positive(park.Capture().glass);
            Assert.AreEqual(1,yard.State.bales);
        }

        [TestCase(4f)]
        [TestCase(5f)]
        [TestCase(6f)]
        public void MeasureQuarterPatrol(float interval)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Game/Scenes/City.unity");
            var config = Object.Instantiate(city.config);
            try
            {
                var source = scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<CityShift>(true)).First();
                city.sale = city.helper.position = source.sale;
                for (int i=0;i<city.plastic.Length;i++) city.plastic[i].position = source.plastic[i].position;
                config.residents.litterSeconds = interval;
                city.config = config;
                model = new ShiftModel(40,config,new ProductionLine(config.crusherRecipe));
                var park = new ParkSession(model,city,config.park);
                var yard = new Playground(config.playground,park,model,city);
                upkeep = new CityUpkeep(city,model,park,yard,new MarketSession(city,model,yard),new SystemTimeProvider());
                field = new BottleField(city.plastic,new[] {Point(-40)},city.bottlePrefab,root.transform,config,upkeep);
                foreach (var item in city.plastic) field.Take(item);
                model.Restore(new ShiftSnapshot {street=new bool[40],completed=config.district.quests.Length,
                    next=Upgrade.Complete,elapsed=config.residents.tutorialSeconds+1});
                var driver = new AssistantDriver(city.helper,new View(),field,model,city.sale);
                for (int i=0;i<180*60;i++)
                {
                    upkeep.Tick(1f/60,false,null,field);
                    driver.Tick(1f/60);
                }
                var d = model.Residents.districts[0];
                Debug.Log($"Quarter patrol {interval}s: sold {model.Sold}, cash {model.Cash}, litter {d.Count}, anger {d.anger:F2}");
                Assert.Positive(model.Sold);
                Assert.LessOrEqual(model.Sold+driver.Load+d.Count,180/interval);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                Object.DestroyImmediate(config);
            }
        }

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(root);

        [Test]
        public void DistrictRefillsOneSlotPerInterval()
        {
            var district = model.Residents.districts[0];
            Assert.AreEqual(3,district.Count);
            upkeep.Tick(plan.litterSeconds*.5f,false,null,field);
            Assert.AreEqual(3,district.Count);
            upkeep.Tick(plan.litterSeconds*.5f,false,null,field);
            Assert.AreEqual(4,district.Count);
        }

        Transform Item(Cargo cargo) => upkeep.NearestGround(0,Vector3.zero,float.PositiveInfinity,cargo);

        [TestCase(Cargo.Bottle)]
        [TestCase(Cargo.Cardboard)]
        [TestCase(Cargo.Glass)]
        public void GroundItemPaysOnlyAtKiosk(Cargo kind)
        {
            var item = Item(kind);
            model.Residents.districts[0].anger = 50;
            city.worker.position = item.position;
            int cash = model.Cash;
            Assert.True(upkeep.TryCollect(field));
            Assert.AreEqual(50,model.Residents.districts[0].anger);
            Assert.AreEqual(kind,model.Load);
            Assert.AreEqual(1,model.Count);
            Assert.AreEqual(cash,model.Cash);
            Assert.False(item.gameObject.activeSelf);
            Assert.AreEqual(40,model.Cleaned);
            model.Sell(false);
            Assert.AreEqual(cash+model.Price(kind,Kiosk.Residential),model.Cash);
            upkeep.Tick(plan.litterSeconds*plan.litterSlots,false,null,field);
            Assert.True(item.gameObject.activeSelf);
        }

        [Test]
        public void LoadingTruckTakesOnlyCratesFromMixedBag()
        {
            model.Add(Cargo.Bottle);
            model.Add(Cargo.Block);
            model.Add(Cargo.Crate);
            var factory = yard.State.factory;
            var trip = factory.delivery;
            trip.Accept(city.config.delivery,true);
            Assert.True(trip.Load(city.config.delivery,factory,model));
            Assert.AreEqual(1,trip.loaded);
            Assert.AreEqual(1,model.Amount(Cargo.Bottle));
            Assert.AreEqual(1,model.Amount(Cargo.Block));
            Assert.AreEqual(0,model.Amount(Cargo.Crate));
            Assert.False(trip.Load(city.config.delivery,factory,model));
        }

        [Test]
        public void MixedLoadRestoresAndOnlyMatchingGoodsAreSold()
        {
            model.MarketOpen = model.PlaygroundOpen = true;
            model.Add(Cargo.Crate);
            model.Add(Cargo.Glass);
            model.Add(Cargo.Bottle);
            model.Add(Cargo.Cardboard);
            model.Add(Cargo.Cardboard);
            Assert.AreEqual(4,model.VisibleLoad);
            model.TogglePickup(PickupBlock.Products);
            var data = model.Capture();
            data.street = new bool[40];
            data = JsonUtility.FromJson<ShiftSnapshot>(JsonUtility.ToJson(data));
            Assert.True(model.Compatible(data));
            model.Restore(data);
            Assert.False(model.CanTakeProduct(Stop.Press,Cargo.Bale));
            Assert.True(model.CanPickUp(Cargo.Glass));
            model.Sell(false,Kiosk.Market);
            model.Sell(false,Kiosk.Playground);
            model.Sell(false,Kiosk.Residential);
            Assert.AreEqual(1,model.Amount(Cargo.Cardboard));
            Assert.AreEqual(1,model.Amount(Cargo.Crate));
            Assert.AreEqual(2,model.Count);
            Assert.AreEqual(city.config.trade.glass+city.config.trade.cardboard+city.config.salePrice,model.Cash);
            data.contents[(int)Cargo.Glass] = -1;
            Assert.False(model.Compatible(data));
        }

        [Test]
        public void FoldedBoxFitsButOtherGoodsCannotExceedSlots()
        {
            model.MarketOpen = true;
            for(int i=1;i<model.Slots;i++) model.Add(Cargo.Glass);
            model.Add(Cargo.Cardboard);
            Assert.False(model.CanCarry(Cargo.Bottle));
            Assert.True(model.CanCarry(Cargo.Cardboard));
            model.Add(Cargo.Cardboard);
            Assert.True(model.Full);
            Assert.False(model.CanCarry(Cargo.Cardboard));
        }

        [Test]
        public void PausedMagnetBlocksAllProductionWithoutPreventingDeposit()
        {
            model.Restore(new ShiftSnapshot { street=new bool[40], next=Upgrade.Assistant });
            Assert.False(model.Has(Upgrade.Conveyor));
            model.Add(Cargo.Bottle);
            model.Add(Cargo.Crate);
            model.TogglePickup(PickupBlock.Paused);
            Assert.True(model.Deposit());
            Assert.AreEqual(1,model.Amount(Cargo.Crate));
            model.Line.Advance(model.Line.Recipe.secondsPerItem);
            Assert.False(model.PickUpProduct());
            Assert.AreEqual(1,model.Line.Output);
            foreach(Cargo item in System.Enum.GetValues(typeof(Cargo)))
                Assert.False(model.AllowsPickup(item));
            model.ReservedOutput=Stop.Crusher;
            Assert.False(model.CanTakeProduct(Stop.Crusher,Cargo.Flakes));
            model.TogglePickup(PickupBlock.Products);
            model.TogglePickup(PickupBlock.Paused);
            Assert.False(model.PickUpProduct());
            Assert.AreEqual(1,model.Line.Output);
            model.TogglePickup(PickupBlock.Products);
            Assert.True(model.PickUpProduct());
            Assert.AreEqual(1,model.Amount(Cargo.Crate));
            Assert.AreEqual(1,model.Amount(Cargo.Flakes));
        }

        [Test]
        public void UpgradedBackpackMixesUntilFull()
        {
            model.Add(Cargo.Cardboard);
            var glass = Item(Cargo.Glass);
            city.worker.position = glass.position;
            Assert.True(upkeep.TryCollect(field));
            Assert.False(glass.gameObject.activeSelf);
            Assert.AreEqual(1,model.Amount(Cargo.Glass));
            Assert.AreEqual(1,model.Amount(Cargo.Cardboard));
            while (!model.Full) model.Add(Cargo.Cardboard);
            var box = Item(Cargo.Cardboard);
            city.worker.position = box.position;
            Assert.False(upkeep.TryCollect(field));
            Assert.True(box.gameObject.activeSelf);
            Assert.AreEqual(2,model.Residents.districts[0].Count);
        }

        [TestCase(Cargo.Glass)]
        [TestCase(Cargo.Cardboard)]
        public void HelperUsesOpenCounterAndResumesAtGate(Cargo kind)
        {
            park.Capture().running = true;
            System.Array.Fill(yard.State.cleared,true);
            yard.State.installed = city.config.playground.seats;
            yard.Refresh();
            city.marketSale = Point(0);
            city.marketSale.position = new Vector3(-9,0,city.config.marketTarget);
            AssistantDriver Create() => new AssistantDriver(city.helper,new View(),field,model,city.sale,city.marketSale);
            var driver = Create();
            int cash = model.Cash;
            driver.Restore(true,1,0,kind);
            for(int i=0; i<10 && driver.GateStep==0; i++) driver.Tick(20);
            Assert.AreEqual(1,driver.GateStep);
            Assert.AreEqual(cash,model.Cash);
            var resumed = Create();
            resumed.Restore(true,1,driver.ReturnStep,kind,driver.GateStep,driver.Route);
            resumed.Tick(20);
            resumed.Tick(20);
            var p = city.config.playground;
            var destination = kind == Cargo.Glass ? city.marketSale.position : p.origin+p.sale;
            Assert.AreEqual(destination.x,city.helper.position.x,.01f);
            Assert.AreEqual(destination.z,city.helper.position.z,.01f);
            Assert.AreEqual(cash+(kind==Cargo.Glass ? city.config.trade.glass : city.config.trade.cardboard),model.Cash);
        }

        [TestCase(Cargo.Glass)]
        [TestCase(Cargo.Cardboard)]
        public void HelperResumesTripWithCorrectCargo(Cargo kind)
        {
            var view = new View();
            var item = Item(kind);
            model.Residents.districts[0].anger = 50;
            city.helper.position = item.position;
            var driver = new AssistantDriver(city.helper,view,field,model,city.sale);
            for(int i=0;i<10 && !driver.Returning;i++) driver.Tick(10);
            Assert.True(driver.Returning);
            Assert.AreEqual(50,model.Residents.districts[0].anger);
            Assert.AreEqual(kind,view.shown);
            int amount = driver.Load;
            int cash = model.Cash;
            var save = JsonUtility.FromJson<ShiftSnapshot>(JsonUtility.ToJson(
                new ShiftSnapshot {assistantCargo=driver.LoadKind,assistantLoad=amount,assistantStep=driver.ReturnStep}));
            driver = new AssistantDriver(city.helper,view,field,model,city.sale);
            driver.Restore(true,save.assistantLoad,save.assistantStep,save.assistantCargo);
            Assert.AreEqual(kind,view.shown);
            for(int i=0;i<10 && driver.Returning;i++) driver.Tick(10);
            Assert.AreEqual(cash+amount*model.Price(kind,Kiosk.Residential),model.Cash);
        }
    }
}
