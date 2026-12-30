using NUnit.Framework;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class ShiftModelTests
    {
        [TestCase(186, 81, 260)]
        [TestCase(186, 116, 130)]
        [TestCase(164, 38, 190)]
        [TestCase(246, 70, 115)]
        public void SignsClearThePlayerAndStayOnScreen(float width, float height, float top)
        {
            var bounds = new Rect(-420,-300,840,600);
            var player = new Rect(-72,-12,144,145);
            var size = new Vector2(width,height);
            var at = RecipeSigns.AvoidPlayer(Vector2.zero,size,player,bounds,top);
            var sign = new Rect(at - size/2,size);
            Assert.IsFalse(player.Overlaps(sign));
            Assert.LessOrEqual(sign.yMax,top);
            Assert.GreaterOrEqual(sign.xMin,bounds.xMin);
            Assert.LessOrEqual(sign.xMax,bounds.xMax);
        }

        [Test]
        public void VolumeSurvivesSaveAndDefaultsToFullMixForOldSaves()
        {
            var model = Create(40);
            model.SetVolume(0, .42f);
            var snapshot = model.Capture();
            snapshot.street = new bool[40];
            var restored = Create(40);
            restored.Restore(JsonUtility.FromJson<ShiftSnapshot>(JsonUtility.ToJson(snapshot)));
            Assert.AreEqual(0, restored.MusicGain);
            Assert.AreEqual(.42f, restored.EffectsGain);
            snapshot.hasVolume = false;
            restored.Restore(snapshot);
            Assert.AreEqual(1, restored.MusicGain);
            Assert.AreEqual(1, restored.EffectsGain);
        }

        [Test]
        public void DetailBoundsIncludeNestedOffsetAndScale()
        {
            var play=new GameObject("Play",typeof(RectTransform)).GetComponent<RectTransform>();
            try {
                var root=new GameObject("Feet",typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(play,false);
                root.anchoredPosition=new Vector2(15,-30);
                var card=new GameObject("Repair",typeof(RectTransform)).GetComponent<RectTransform>();
                card.SetParent(root,false);
                card.anchoredPosition=new Vector2(200,40);
                card.sizeDelta=new Vector2(240,80);
                card.localScale=Vector3.one*.75f;
                Assert.AreEqual(new Rect(125,-20,180,60),RecipeSigns.PanelBounds(card,play));
            }
            finally { UnityEngine.Object.DestroyImmediate(play.gameObject); }
        }

        [TestCase(392,208,212)]
        [TestCase(392,112,80)]
        [TestCase(423,98,74)]
        public void BottomPanelsClearThePlayerAndReturnWhenFree(float width,float height,float bottom)
        {
            var area = new Rect(-475,-300,950,600);
            var size = new Vector2(width,height);
            foreach (float x in new[] {-105f,0f,105f})
            {
                var player = new Rect(x-72,-226,144,150);
                var (at,scale) = ProductionReadout.PanelPosition(area,player,size,bottom);
                var scaled = size * scale;
                var panel = new Rect(at + Vector2.up * area.yMin - scaled/2,scaled);
                Assert.False(panel.Overlaps(player));
            }
            Assert.AreEqual(new Vector2(0,bottom),ProductionReadout.PanelPosition(area,new Rect(0,60,100,100),size,bottom).position);
        }

        ShiftConfig config;

        [SetUp]
        public void SetUp()
        {
            config = UnityEngine.ScriptableObject.CreateInstance<ShiftConfig>();
            config.district = UnityEngine.ScriptableObject.CreateInstance<DistrictPlan>();
            config.crusherRecipe = UnityEngine.ScriptableObject.CreateInstance<ProductionRecipe>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(config.district);
            UnityEngine.Object.DestroyImmediate(config.crusherRecipe);
            UnityEngine.Object.DestroyImmediate(config);
        }

        ShiftModel Create(int total) => new(total, config, new ProductionLine(config.crusherRecipe));

        static void Deliver(ShiftModel shift, int count, bool processed)
        {
            for (int i=0; i<count; i++)
            {
                shift.Collect(shift.Cleaned < shift.Total, false);
                if (!processed) shift.Sell(false);
                else
                {
                    Assert.IsTrue(shift.Deposit());
                    shift.AdvanceProduction(shift.Line.Recipe.secondsPerItem);
                    while (shift.PickUpProduct()) shift.Sell(false);
                }
            }
        }

        [Test]
        public void CoachFollowsCargoAndRespectsExplicitRoutes()
        {
            var model = Create(40);
            string Step(Destination goal, string route = null) =>
                model.Tutorial.Hint(model,goal,route,new DeliveryState(),false,0);
            Assert.AreEqual("coach.move",Step(Destination.Gather));
            model.TogglePickup(PickupBlock.Plastic);
            Assert.IsNull(Step(Destination.Gather));
            model.TogglePickup(PickupBlock.Plastic);
            model.Collect(true,false);
            Assert.AreEqual("coach.move",Step(Destination.Gather), "Spawn pickup is not movement");
            model.Tutorial.Complete(Lessons.Movement);
            Assert.AreEqual("coach.collect",Step(Destination.Gather));
            Assert.AreEqual("coach.sell",Step(Destination.Sell));
            Assert.IsNull(Step(Destination.Sell,"nav.Plastic"));
            Assert.IsNull(Step(Destination.Sell,"civic.fix0"));
            model.Sell(false);
            Deliver(model,24,false);
            Assert.AreEqual("coach.pack",Step(Destination.Gather));
            Assert.IsTrue(model.Buy(Upgrade.Backpack));
            Assert.AreEqual("coach.build",Step(Destination.Gather));
        }

        [Test]
        public void PickupLessonsPauseForRoutesAndPersistAcrossSaves()
        {
            var model = Create(40);
            string Step(string route = null) =>
                model.Tutorial.Hint(model, Destination.Gather, route, new DeliveryState(), false, 0);
            Deliver(model, 1, false);
            Assert.AreEqual("coach.magnet", Step());
            model.Tutorial.AdvancePickup(Step(), 2, 5);
            model.Tutorial.AdvancePickup(Step("nav.Plastic"), 10, 5);
            Assert.AreEqual("coach.magnet", Step());
            model.Tutorial.AdvancePickup(Step(), 3, 5);
            var save = model.Capture();
            save.street = new bool[40];
            model = Create(40);
            model.Restore(save);
            Assert.AreEqual("coach.filter", Step());
            model.Tutorial.AdvancePickup(Step(), 5, 5);
            Assert.AreEqual("coach.again", Step());
            model.Tutorial.Toggle();
            Assert.IsNull(Step());
            model.Tutorial.Toggle();
            Assert.AreEqual("coach.magnet", Step());
        }

        [Test]
        public void CoachSavesSaleAndOptOutWithoutResettingCash()
        {
            var model = WithCrusher();
            Deliver(model,1,true);
            Assert.AreNotEqual(Lessons.None,model.Tutorial.Progress & Lessons.Recycling);
            model.Tutorial.Toggle();
            var save = model.Capture();
            save.street = new bool[40];
            var restored = Create(40);
            restored.Restore(UnityEngine.JsonUtility.FromJson<ShiftSnapshot>(UnityEngine.JsonUtility.ToJson(save)));
            Assert.IsFalse(restored.Tutorial.Enabled);
            Assert.AreEqual(model.Tutorial.Progress,restored.Tutorial.Progress);
            restored.Tutorial.Toggle();
            Assert.IsTrue(restored.Tutorial.Enabled);
            Assert.AreEqual(Lessons.None,restored.Tutorial.Progress & Lessons.Recycling);
            Assert.AreEqual(model.Cash,restored.Cash);
            Assert.IsTrue(restored.Has(Upgrade.Crusher));
        }

        [Test]
        public void CoachExplainsComplaintsUntilPanelOpened()
        {
            var model = Create(40);
            var data = model.Capture();
            data.street = new bool[40];
            data.next = Upgrade.Complete;
            model.Restore(data);
            model.Residents.districts[0].anger = config.residents.complaints;
            string Step(string route) => model.Tutorial.Hint(model,Destination.Gather,route,new DeliveryState(),false,1);
            Assert.AreEqual("coach.city",Step(null));
            Assert.IsNull(Step("nav.Press"));
            Assert.AreEqual("coach.press",Step("yard.feed"));
            model.Tutorial.Complete(Lessons.Residents);
            Assert.IsNull(Step(null));
        }

        [Test]
        public void CoachCoversFirstTripOnly()
        {
            var model = WithCrusher();
            var trip = new DeliveryState { phase = Trip.Loading };
            string Step(string route) => model.Tutorial.Hint(model,Destination.Wait,route,trip,false,0);
            Assert.AreEqual("coach.load",Step("trip.load"));
            trip.phase = Trip.Outbound;
            Assert.AreEqual("coach.drive",Step("trip.drive"));
            trip.phase = Trip.Unloading;
            Assert.IsNull(Step("civic.fix3"));
            trip.phase = Trip.Returning;
            Assert.AreEqual("coach.return",Step("trip.home"));
            trip.completed++;
            trip.phase = Trip.Available;
            Assert.IsNull(Step("trip.accept"));
        }

        ShiftModel WithCrusher()
        {
            var model = Create(40);
            Deliver(model, 25, false);
            Assert.IsTrue(model.Buy(Upgrade.Backpack));
            Assert.IsTrue(model.Buy(Upgrade.Crusher));
            return model;
        }

        [Test]
        public void SingleBottleStartsImmediatelyAndLoadingDoesNotResetProgress()
        {
            var model = WithCrusher();
            model.Collect(true, false);
            Assert.IsTrue(model.Deposit());
            Assert.IsTrue(model.Line.Running);
            model.AdvanceProduction(.2f);
            model.Collect(true, false);
            Assert.IsTrue(model.Deposit());
            Assert.IsFalse(model.PickUpProduct());
            model.AdvanceProduction(.2f);
            Assert.AreEqual(1, model.Line.Output);
            Assert.AreEqual(1, model.Line.Input);
            Assert.IsTrue(model.PickUpProduct());
            Assert.IsFalse(model.Deposit());
            Assert.AreEqual(0, model.Cash);
            model.Sell(true);
            Assert.AreEqual(5, model.Cash);
            Assert.AreEqual(1, model.Count);
            model.Sell(false);
            model.Sell(false);
            Assert.AreEqual(15, model.Cash);
        }

        [Test]
        public void FullStoragePausesQueueUntilPickup()
        {
            config.crusherRecipe.outputCapacity = 1;
            var model = WithCrusher();
            for (int i = 0; i < 2; i++)
            {
                model.Collect(false, false);
                Assert.IsTrue(model.Deposit());
            }
            model.AdvanceProduction(20);
            Assert.AreEqual(1, model.Line.Output);
            Assert.AreEqual(1, model.Line.Input);
            Assert.IsFalse(model.Line.CanLoad);
            Assert.IsTrue(model.PickUpProduct());
            Assert.IsTrue(model.Line.Running);
            model.AdvanceProduction(.39f);
            Assert.AreEqual(0, model.Line.Output);
            model.AdvanceProduction(.02f);
            Assert.AreEqual(1, model.Line.Output);
        }

        [Test]
        public void TenBottlesFinishInFourSeconds()
        {
            var model = WithCrusher();
            for (int i = 0; i < 10; i++)
            {
                model.Collect(false, false);
                Assert.IsTrue(model.Deposit());
            }
            Assert.IsFalse(model.Line.CanLoad);
            model.AdvanceProduction(4);
            Assert.AreEqual(10, model.Line.Output);
            Assert.AreEqual(0, model.Line.Input);
        }

        [Test]
        public void SaveRestoresContributionsAndDoesNotRepeatRewards()
        {
            config.district.quests = new[]
            {
                new DistrictPlan.Quest { goal = DistrictPlan.Goal.Sales, target = 5, reward = 10 },
                new DistrictPlan.Quest { goal = DistrictPlan.Goal.Purchase, upgrade = Upgrade.Backpack, reward = 5 }
            };
            var model = Create(40);
            Deliver(model, 5, false);
            Assert.IsTrue(model.Buy(Upgrade.Backpack));
            Assert.IsTrue(model.Buy(Upgrade.Crusher));
            Assert.IsFalse(model.Has(Upgrade.Crusher));
            Assert.AreEqual(15, model.Paid);
            var data = model.Capture();
            data.street = new bool[40];
            var restored = Create(40);
            restored.Restore(UnityEngine.JsonUtility.FromJson<ShiftSnapshot>(UnityEngine.JsonUtility.ToJson(data)));
            Deliver(restored, 17, false);
            Assert.AreEqual(85, restored.Cash);
            Assert.AreEqual(2, restored.Completed);
            Assert.IsTrue(restored.Buy(Upgrade.Crusher));
            Assert.AreEqual(0, restored.Cash);
            Assert.AreEqual(0, restored.Paid);
        }

        [Test]
        public void SaveResumesProductionWithoutDuplicatingStock()
        {
            var model = WithCrusher();
            model.Collect(false, false);
            model.Deposit();
            model.AdvanceProduction(.2f);
            var data = model.Capture();
            data.street = new bool[40];
            var restored = Create(40);
            restored.Restore(data);
            restored.AdvanceProduction(.2f);
            Assert.IsTrue(restored.PickUpProduct());
            Assert.IsFalse(restored.PickUpProduct());
            Assert.AreEqual(1, restored.Count);
        }

        [Test]
        public void ConveyorPaysOnceWhenDeliveryReachesKiosk()
        {
            var model = WithCrusher();
            Deliver(model, 20, true);
            model.Buy(Upgrade.Assistant);
            Deliver(model, 30, true);
            Assert.IsTrue(model.Buy(Upgrade.Conveyor));
            model.Collect(false, false);
            model.Deposit();
            model.AdvanceProduction(.4f);
            Assert.IsFalse(model.PickUpProduct());
            Assert.AreEqual(0, model.Cash);
            model.AdvanceProduction(.4f);
            model.AdvanceProduction(1);
            Assert.AreEqual(10, model.Cash);
            Assert.AreEqual(0, model.Line.Output);
        }

        [Test]
        public void FirstRouteOpensParkWithoutDoubleCharging()
        {
            var shift = Create(40);
            Assert.That(shift.Capacity, Is.EqualTo(5));
            Deliver(shift,5,false);
            Assert.That(shift.Cash, Is.EqualTo(25));
            Assert.IsTrue(shift.Buy(Upgrade.Backpack));
            Assert.That(shift.Capacity, Is.EqualTo(10));
            Deliver(shift,20,false);
            Assert.IsTrue(shift.Buy(Upgrade.Crusher));
            Deliver(shift,20,true);
            Assert.IsTrue(shift.Buy(Upgrade.Assistant));
            Deliver(shift,30,true);
            Assert.IsTrue(shift.Buy(Upgrade.Conveyor));
            Deliver(shift,50,true);
            Assert.IsTrue(shift.Buy(Upgrade.Park));
            Assert.IsFalse(shift.Buy(Upgrade.Park));
            Assert.AreEqual(0,shift.Cash);
            Assert.AreEqual(40,shift.Cleaned);
        }

        [Test]
        public void ParkNeedsCleanStreetsEvenWithEnoughCash()
        {
            var shift = Create(200);
            Deliver(shift,165,false);
            Assert.IsFalse(shift.Buy(Upgrade.Assistant));
            shift.Buy(Upgrade.Backpack);
            shift.Buy(Upgrade.Crusher);
            shift.Buy(Upgrade.Assistant);
            Assert.AreEqual(500,shift.Cash);
            Assert.IsFalse(shift.Buy(Upgrade.Conveyor));
            Assert.IsFalse(shift.Buy(Upgrade.Park));
        }

        [Test]
        public void AssistantCanWorkWhileBackpackIsFull()
        {
            var shift = Create(40);
            for(int i=0;i<5;i++) shift.Collect(true,false);
            Assert.Throws<System.InvalidOperationException>(()=>shift.Collect(true,false));
            shift.Collect(true,true);
            shift.Sell(true);
            Assert.AreEqual(5,shift.Count);
            Assert.AreEqual(6,shift.Cleaned);
            Assert.AreEqual(5,shift.Cash);
        }
    }
}
