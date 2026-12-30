using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrashEmpire.Tests
{
    // Reproducible first-shift benchmark. Uses scene pickups, production, economy and clock.
    // Walks straight segments via gates. No collision avoidance, input latency or menu time.
    public sealed class EconomyRunTests : IAssistantView, IGameAudio, IShiftInput
    {
        void IAssistantView.Pickup() {}
        void IAssistantView.SetLoad(int count,int capacity,Cargo cargo) {}
        void IGameAudio.Play(Sound sound) {}
        void IGameAudio.SetMusic(MusicZone zone) {}
        bool IShiftInput.PausePressed => false;
        void IShiftInput.CancelDrag() {}
        Vector2 IShiftInput.InputDirection(Vector2 center,float radius) => Vector2.zero;

        const float Dt=.05f;
        Scene scene;
        CityShift city;
        ShiftConfig c;
        ShiftModel m;
        BottleField field;
        AssistantDriver helper;
        ParkSession park;
        Playground yard;
        PlaygroundPlan p;
        MarketSession market;
        FactorySession factory;
        CityUpkeep upkeep;
        DeliverySession delivery;
        CityNavigation navigation;
        Vector3 At => city.worker.position;
        int helperCash, processedGlass;
        float travel, waiting, previous;
        string stage;
        float speed;
        int marketLoads,glassSold;
        float glassTripTime;
        float sorterBlocked;
        bool fullRun;
        int claims;
        SalvageSession east;
        ScrapTow tow;

        [SetUp]
        public void Setup()
        {
            scene=EditorSceneManager.OpenPreviewScene("Assets/Game/Scenes/City.unity");
            city=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<CityShift>(true)).Single();
            city.worker.GetComponent<CharacterController>().enabled=false;
            c=city.config;
            p=c.playground;
            m=new ShiftModel(city.plastic.Length,c,new ProductionLine(c.crusherRecipe));
            park=new ParkSession(m,city,c.park);
            yard=new Playground(p,park,m,city);
            market=new MarketSession(city,m,yard);
            upkeep=new CityUpkeep(city,m,park,yard,market,new SystemTimeProvider());
            field=new BottleField(city.plastic,city.supplies,city.bottlePrefab,city.transform,c,upkeep);
            helper=new AssistantDriver(city.helper,this,field,m,city.sale,city.marketSale);
            factory=new FactorySession(upkeep,city,c.factory,m,yard,park,market,this);
            var camera=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>(true)).First();
            delivery=new DeliverySession(city,camera,m,factory,yard,this,this,c.delivery);
            navigation=new CityNavigation(city,m,upkeep,yard,factory,delivery);
            marketLoads=glassSold=0;
            glassTripTime=sorterBlocked=0;
            fullRun=false;
            claims=0;
            stage="start";
            helperCash=processedGlass=0;
            travel=waiting=previous=0;
        }

        [TearDown]
        public void Cleanup() => EditorSceneManager.ClosePreviewScene(scene);

        void Mark(string label)
        {
            Debug.Log($"BENCH {label} t={m.Elapsed:F0} delta={m.Elapsed-previous:F0} cash={m.Cash} helper={helperCash} walk={travel:F0} wait={waiting:F0} glass={processedGlass}");
            previous=m.Elapsed;
            stage=label;
        }

        void Step()
        {
            if(fullRun){
                m.Journal.Advance(Dt,m,yard,park);
                long now=100000+(long)m.Elapsed;
                upkeep.RefreshRequests(now);
                for(int i=0;i<DistrictRequests.Areas;i++)
                    if(yard.State.ClaimRequest(i,m,now)) claims++;
                east.Tick(Dt);
                tow.Tick(Dt);
            }
            if(m.Elapsed>5400 || m.Elapsed-previous>1500)
                Assert.Fail($"Stall after {stage}, t={m.Elapsed}, {At} {m.Load} x{m.Count}, cash {m.Cash}, clean {m.Cleaned}/{park.Clean}/{yard.Total-yard.State.Clean}/{market.Clean}, {yard.State.blocks} blocks, {yard.State.boxes} boxes {yard.State.bales} bales, {helperCash} helper");
            // Isolate route economics from incidents. Damage and recovery have separate tests.
            upkeep.Tick(Dt,delivery.Driving,_=>false,field);
            park.Tick(Dt);
            yard.Tick(Dt);
            int sorted=factory.State.sorted;
            if(factory.Hired && !factory.Molding && sorted>=c.factory.SortedCapacity) sorterBlocked+=Dt;
            factory.Tick(Dt);
            if(factory.State.sorted>sorted) processedGlass++;
            market.Tick(Dt);
            m.AdvanceProduction(Dt,yard.Reserve);
            if(m.Has(Upgrade.Assistant))
            {
                int before=m.Sold;
                var kind=helper.LoadKind;
                helper.Tick(Dt);
                if(m.Sold>before)
                    helperCash+=(m.Sold-before)*m.Price(kind,m.Buyer(kind).Value);
            }
        }

        void Wait(float seconds)
        {
            for(float t=0;t<seconds;t+=Dt) { waiting+=Dt; Step(); }
        }

        void Walk(Vector3 goal)
        {
            goal.y=c.groundHeight;
            while(Vector3.Distance(At,goal)>.01f)
            {
                city.worker.position=Vector3.MoveTowards(At,goal,speed*Dt);
                travel+=Dt;
                Step();
            }
        }

        void Sell()
        {
            Walk(city.sale);
            while(m.Count>0)
            {
                Assert.AreEqual(Kiosk.Residential,m.Buyer(m.Load));
                m.Sell(false);
                Wait(c.saleInterval);
            }
        }

        void Crush()
        {
            Walk(city.crusher);
            while(m.Count>0)
            {
                if(m.Deposit()) Wait(c.saleInterval);
                else Wait(Dt);
            }
            if(m.Has(Upgrade.Conveyor)) return;
            var belt=city.line.GetComponent<ConveyorView>();
            Walk(belt.transform.TransformPoint(belt.pickup));
            while(m.Line.Input+m.Line.Output>0)
            {
                if(m.PickUpProduct()) Wait(c.saleInterval);
                else Wait(Dt);
            }
            Sell();
        }

        void Street(int limit,bool plasticOnly)
        {
            while(m.Count<limit)
            {
                var item=field.Nearest(At,kind:plasticOnly || m.Count>0 ? Cargo.Bottle : null);
                if(!item)
                {
                    if(m.Count>0) break;
                    Wait(.5f);
                    continue;
                }
                Walk(item.position);
                if(!item.gameObject.activeSelf) continue;
                var kind=field.Kind(item);
                bool initial=field.Take(item);
                if(kind==Cargo.Bottle) m.Collect(initial,false);
                else m.Add(kind);
                Wait(c.pickupInterval);
                if(kind!=Cargo.Bottle) break;
            }
        }

        void Quarter()
        {
            while(!m.Has(Upgrade.Park))
            {
                if(m.Ready)
                {
                    var next=m.Next;
                    if(next==Upgrade.Park) Walk(city.gate);
                    Assert.True(m.Buy(next));
                    Mark(next.ToString());
                    continue;
                }

                Street(m.Capacity,false);
                if(m.Load==Cargo.Bottle && m.Has(Upgrade.Crusher)) Crush();
                else Sell();
            }
        }

        void Park()
        {
            while(!park.Running)
            {
                Walk(Vector3.zero);
                while(!m.Full && park.Clean<park.Total)
                {
                    Walk(park.Target());
                    if(park.TryCollect(Dt)) Wait(c.pickupInterval);
                }
                if(m.Count>0)
                {
                    Walk(city.gate);
                    Crush();
                    Walk(city.gate);
                }
                else Walk(park.Target());
            }
            yard.Refresh();
            Mark("fountain");
        }

        Vector3 West => new Vector3(-c.halfWidth,0,p.origin.z);
        Vector3 North => new Vector3(0,0,c.passageStart);
        Vector3 MarketGate => new Vector3(0,0,c.passageEnd);

        void FeedOrSell()
        {
            Walk(p.origin+(yard.Built ? p.intake : p.sale));
            while(m.Carries(Cargo.Cardboard)) Wait(Dt);
            Cardboard(false);
            if (m.Carries(Cargo.Bale))
            {
                Walk(p.origin+p.sale);
                while(m.Carries(Cargo.Bale)) Wait(Dt);
            }
        }

        void Cardboard(bool allow)
        {
            if(m.AllowsPickup(Cargo.Cardboard)!=allow) m.TogglePickup(PickupBlock.Cardboard);
        }

        void CashBales()
        {
            if(yard.State.bales>0) navigation.Choose(navigation.Places.Single(x=>x.Id==Stop.Press));
            Walk(p.origin+p.output);
            navigation.EndRoute();
            while(!m.Full && yard.State.bales>0) Wait(Dt);
            Walk(p.origin+p.sale);
            while(m.Count>0) Wait(Dt);
        }

        void ClearPlayground()
        {
            Walk(West);
            while(yard.State.Clean<yard.Total || !yard.Hired)
            {
                if(yard.CanBuy(false) || yard.CanBuy(true))
                {
                    bool team=yard.Built;
                    yard.Buy(team);
                    if(team ? yard.Hired : yard.Built) Mark(team ? "loader" : "press");
                    continue;
                }
                if(yard.State.bales>0) { CashBales(); continue; }
                Cardboard(true);
                while(!m.Full)
                {
                    int i=yard.Nearest();
                    if(i<0)
                    {
                        if(m.Count>0) break;
                        Walk(p.origin+p.supply);
                        while(!m.Full && (yard.State.stock>0 || m.Count==0)) Wait(Dt);
                        break;
                    }
                    var point=p.litter[i];
                    Walk(p.origin+new Vector3(point.x,0,point.y));
                    Wait(.15f);
                }
                FeedOrSell();
            }
            while(yard.State.bales>0) CashBales();
            Mark("yard clean");
        }

        void Plastic(int bottles)
        {
            Walk(West);
            while(bottles>0)
            {
                Street(Mathf.Min(bottles,m.Capacity),true);
                bottles-=m.Count;
                Crush();
            }
            Walk(West);
        }

        void Carousel()
        {
            Cardboard(false);
            Plastic(p.seats*p.inputPerUnit);
            Walk(p.origin+p.output);
            while(m.Count<p.seats) Wait(Dt);
            Walk(p.origin+p.repair);
            while(!yard.Finished) Wait(Dt);
            yard.Refresh();
            Mark("carousel");
        }

        void Market()
        {
            while(!market.Clear)
            {
                Cardboard(true);
                Walk(West);
                Walk(North);
                Walk(MarketGate);
                while(!market.Clear && !m.Full)
                {
                    Walk(market.Guide(out _));
                    Wait(.15f);
                }
                Walk(MarketGate);
                Walk(North);
                Walk(West);
                marketLoads++;
                FeedOrSell();
            }
            Mark("market clean");
            while(yard.State.bales>0 || yard.State.boxes>=p.inputPerUnit || yard.State.remaining>0)
            {
                if(yard.State.bales==0) Wait(Dt); else CashBales();
            }
            Mark("market sold");
        }

        void Industry()
        {
            while(!factory.Molding)
            {
                if(m.Cash>0)
                {
                    bool worker=factory.Sorting && !factory.Hired;
                    factory.Buy(worker);
                    if(factory.Molding || worker && factory.Hired || !worker && factory.Sorting && !factory.Hired)
                        Mark(factory.Molding ? "molder" : worker ? "sorter worker" : "sorter");
                    continue;
                }
                if(factory.Hired && factory.State.sorted>=Mathf.Min(c.factory.SortedCapacity,m.Capacity))
                {
                    float started=m.Elapsed;
                    var gate=new Vector3(c.industry.entranceX,0,p.origin.z-p.halfSize.y);
                    navigation.Choose(navigation.Places.Single(x=>x.Id==Stop.Sorter));
                    Assert.AreEqual(Stop.Sorter,m.ReservedOutput);
                    Walk(gate);
                    Walk(c.factory.sortingPosition+c.factory.output);
                    navigation.EndRoute();
                    while(!m.Full && factory.State.sorted>0) Wait(Dt);
                    Walk(gate);
                    Walk(West);
                    Walk(North);
                    Walk(MarketGate);
                    glassSold+=m.Count;
                    Walk(city.marketSale.position);
                    while(m.Count>0) Wait(Dt);
                    Walk(MarketGate);
                    Walk(North);
                    Walk(West);
                    glassTripTime+=m.Elapsed-started;
                    continue;
                }
                Cardboard(true);
                Walk(p.origin+p.supply);
                while(!m.Full && (yard.State.stock>0 || m.Count==0)) Wait(Dt);
                FeedOrSell();
                while(yard.State.bales==0) Wait(Dt);
                CashBales();
            }
        }

        void Contract()
        {
            delivery.Accept(true);
            int required=c.delivery.crates*c.factory.blocksPerCrate;
            Plastic(required*p.inputPerUnit);
            Mark("plastic collected");
            var gate=new Vector3(c.industry.entranceX,0,p.origin.z-p.halfSize.y);
            while(required>0)
            {
                Walk(p.origin+p.output);
                // A finished bale may share this output with the blocks for the order.
                while(!m.Full && m.Amount(Cargo.Block)<required) Wait(Dt);
                Assert.Positive(m.Amount(Cargo.Block));
                required-=m.Amount(Cargo.Block);
                Walk(gate);
                Walk(c.factory.moldingPosition+c.factory.intake);
                while(m.Carries(Cargo.Block)) Wait(Dt);
                if(required>0) Walk(gate);
            }
            Walk(c.delivery.boarding);
            while(!delivery.Ready) { delivery.Load(Dt); Wait(Dt); }
            Assert.IsTrue(delivery.CanBoard);
            delivery.Board();
            Assert.IsFalse(delivery.CanBoard);
            Mark("departure");
            while(delivery.Driving)
            {
                var delta=c.delivery.Point(delivery.State.waypoint)-delivery.Position;
                delivery.Advance(Dt,new Vector2(delta.x,delta.z).normalized);
                Step();
            }
            Assert.True(delivery.State.ClaimBackhaul(delivery.State.completed,m));
            Mark("finish");
            Debug.Log($"ROUTES market loads={marketLoads}, sorted sold={glassSold} in {glassTripTime:F0}s, full sorter before molder={sorterBlocked:F0}s");
            if(!fullRun) Assert.That(m.Elapsed,Is.InRange(30f*60,60f*60));
            if(!fullRun) Assert.Positive(glassSold);
            Assert.Positive(helperCash);
            Assert.AreEqual(1,delivery.State.completed);
            Assert.AreEqual(m.Total,m.Cleaned);
            Assert.True(park.Running && yard.Finished && market.Clear);
        }

        [Test]
        public void FullRunToAirport()
        {
            fullRun=true;
            speed=c.moveSpeed;
            east=new SalvageSession(m,yard,city);
            tow=new ScrapTow(city,east);
            helper=new AssistantDriver(city.helper,this,field,m,city.sale,city.marketSale,yard,city.crusher);
            Quarter();
            Assert.True(yard.State.rewards.ClaimDay(m,100000));
            Park();
            ClearPlayground();
            Carousel();
            Market();
            Industry();
            Contract();
            if(m.Carries(Cargo.Bale)) CashBales();
            if(m.AllowsPickup(Cargo.Bale)) m.TogglePickup(PickupBlock.Products);
            Assert.True(factory.Porter.Hire());
            while(delivery.State.completed<c.salvage.trips || m.Cash<c.salvage.admission){
                delivery.Accept(true);
                Walk(West);
                while(yard.State.MissingPlastic(p,m)>m.Line.Input+m.Line.Output){
                    Street(m.Capacity,true);
                    Crush();
                }
                Walk(West);
                Walk(new Vector3(c.industry.entranceX,0,p.origin.z-p.halfSize.y));
                Walk(c.delivery.boarding);
                while(!delivery.Ready) Wait(Dt);
                delivery.Board();
                Assert.True(delivery.Driving);
                while(delivery.Driving){
                    var delta=c.delivery.Point(delivery.State.waypoint)-delivery.Position;
                    delivery.Advance(Dt,new Vector2(delta.x,delta.z).normalized);
                    Step();
                }
                Assert.True(delivery.State.ClaimBackhaul(delivery.State.completed,m));
                Mark("repeat");
            }
            Assert.True(east.TryUnlock(false));
            Debug.Log($"FULLRUN yard t={m.Elapsed:F0} trips={delivery.State.completed} balance={m.Cash}");
            Walk(c.salvage.Entry);
            Walk(c.salvage.Yard(-7,-3));
            Mark("yard entry");
            while(!east.CanUnlock(true)){
                if(!yard.State.haulerHired && m.Cash>=c.salvage.haulerCost) east.Hauler.Hire();
                east.Guide();
                Walk(east.Target);
                east.Act();
                if(east.FrameReward>0) Assert.True(east.ClaimFrame());
                do { Step(); } while(east.Busy);
            }
            Assert.True(east.TryUnlock(true));
            Debug.Log($"FULLRUN airport t={m.Elapsed:F0} cars={yard.State.vehicles} balance={m.Cash}");
            Walk(c.salvage.YardDoor);
            Walk(c.salvage.AirDoor);
            while(!yard.State.airportRestored){
                east.Guide();
                Walk(east.Target);
                east.Act();
                do { Step(); } while(east.Busy);
            }
            Debug.Log($"FULLRUN restored t={m.Elapsed:F0} claims={claims} balance={m.Cash}");
            Assert.Positive(claims);
            Assert.AreEqual(m.Cash,m.Journal.earned-m.Journal.spent);
            Assert.LessOrEqual(m.Journal.recent.Count,c.journalSize);
        }

        [TestCase(1f)]
        [TestCase(.65f)]
        public void FirstShift(float walkingEfficiency)
        {
            speed=c.moveSpeed*walkingEfficiency;
            Quarter();
            Park();
            ClearPlayground();
            Carousel();
            Market();
            Industry();
            Contract();
        }
    }
}
