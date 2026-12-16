using NUnit.Framework;

namespace TrashEmpire.Tests
{
    public class ShiftModelTests
    {
        ShiftConfig config;

        [SetUp]
        public void SetUp() => config = UnityEngine.ScriptableObject.CreateInstance<ShiftConfig>();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(config);

        static void Deliver(ShiftModel shift, int count, bool processed)
        {
            for (int i=0; i<count; i++)
            {
                shift.Collect(shift.Cleaned < shift.Total, false);
                shift.Sell(processed, false);
            }
        }

        [Test]
        public void FirstRouteOpensParkWithoutDoubleCharging()
        {
            var shift = new ShiftModel(40, config);
            Assert.That(shift.Capacity, Is.EqualTo(5));
            Deliver(shift,5,true);
            Assert.That(shift.Cash, Is.EqualTo(25));
            Assert.IsTrue(shift.Buy(Upgrade.Backpack));
            Assert.That(shift.Capacity, Is.EqualTo(10));
            Deliver(shift,20,false);
            Assert.IsTrue(shift.Buy(Upgrade.Crusher));
            Deliver(shift,20,true);
            Assert.IsTrue(shift.Buy(Upgrade.Assistant));
            Deliver(shift,50,true);
            Assert.IsTrue(shift.Buy(Upgrade.Park));
            Assert.IsFalse(shift.Buy(Upgrade.Park));
            Assert.AreEqual(0,shift.Cash);
            Assert.AreEqual(40,shift.Cleaned);
        }

        [Test]
        public void ParkNeedsCleanStreetsEvenWithEnoughCash()
        {
            var shift = new ShiftModel(200, config);
            Deliver(shift,165,false);
            Assert.IsFalse(shift.Buy(Upgrade.Assistant));
            shift.Buy(Upgrade.Backpack);
            shift.Buy(Upgrade.Crusher);
            shift.Buy(Upgrade.Assistant);
            Assert.AreEqual(500,shift.Cash);
            Assert.IsFalse(shift.Buy(Upgrade.Park));
        }

        [Test]
        public void AssistantCanWorkWhileBackpackIsFull()
        {
            var shift = new ShiftModel(40, config);
            for(int i=0;i<5;i++) shift.Collect(true,false);
            Assert.Throws<System.InvalidOperationException>(()=>shift.Collect(true,false));
            shift.Collect(true,true);
            shift.Sell(false,true);
            Assert.AreEqual(5,shift.Count);
            Assert.AreEqual(6,shift.Cleaned);
            Assert.AreEqual(5,shift.Cash);
        }
    }
}
