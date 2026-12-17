using NUnit.Framework;

namespace TrashEmpire.Tests
{
    public class ShiftModelTests
    {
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
