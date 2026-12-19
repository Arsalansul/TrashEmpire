using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TrashEmpire.Tests
{
    internal class CityLifeTests
    {
        static ShiftConfig Config => AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset");

        [Test]
        public void PickupChoicesSurvivePauseAndReloadWithoutChangingCargo()
        {
            var c = Config;
            var m = new ShiftModel(40,c,new ProductionLine(c.crusherRecipe));
            Assert.True(m.CanPickUp(Cargo.Bottle));
            m.TogglePickup(PickupBlock.Plastic);
            Assert.False(m.CanPickUp(Cargo.Bottle));
            Assert.True(m.CanPickUp(Cargo.Cardboard));
            m.Add(Cargo.Glass);
            m.TogglePickup(PickupBlock.Paused);
            Assert.False(m.CanPickUp(Cargo.Glass));
            Assert.True(m.AllowsPickup(Cargo.Bale));
            var data = m.Capture();
            data.street = new bool[40];
            var restored = new ShiftModel(40,c,new ProductionLine(c.crusherRecipe));
            restored.Restore(JsonUtility.FromJson<ShiftSnapshot>(JsonUtility.ToJson(data)));
            Assert.False(restored.AutoPickup);
            restored.TogglePickup(PickupBlock.Paused);
            Assert.False(restored.AllowsPickup(Cargo.Bottle));
            Assert.True(restored.CanPickUp(Cargo.Glass));
            Assert.False(restored.CanPickUp(Cargo.Cardboard));
            Assert.AreEqual(1,restored.Count);
        }

        [Test]
        public void RoutesCoverOpenAreasAndShareCivilianPrefabs()
        {
            var crowd = Config.crowd;
            Assert.IsNotEmpty(crowd.people);
            foreach (var body in crowd.people)
            {
                Assert.IsNotNull(body.GetComponent<MeshFilter>().sharedMesh);
                Assert.IsNull(body.GetComponent<Collider>());
            }
            for (int i = 0; i < ResidentState.Areas; i++)
            {
                var route = crowd.Route(i);
                Assert.Positive(route.count);
                Assert.Greater(route.points.Length, 2);
                Assert.Greater(route.facing.sqrMagnitude, 0);
            }
        }

        [Test]
        public void CleaningInterruptsAttackBeforeImpact()
        {
            var p = new ResidentPlan();
            var s = new ResidentState();
            int pending = -1;
            Assert.False(s.Advance(p,1,2000,i => { pending = i; return false; }));
            Assert.AreEqual(0,pending);
            var area = s.districts[0];
            Assert.False(area.broken);
            area.Sweep(p,-1);
            Assert.False(s.Advance(p,1,1,_ => true));
            Assert.True(s.Advance(p,1,2000,_ => true));
            Assert.True(area.broken);
        }

        [TestCase(Kiosk.Playground,Cargo.Cardboard,5)]
        [TestCase(Kiosk.Playground,Cargo.Bale,22)]
        [TestCase(Kiosk.Playground,Cargo.Block,40)]
        [TestCase(Kiosk.Market,Cargo.Glass,8)]
        [TestCase(Kiosk.Market,Cargo.SortedGlass,14)]
        [TestCase(Kiosk.Market,Cargo.Cardboard,4)]
        [TestCase(Kiosk.Residential,Cargo.Crate,240)]
        public void KiosksPayByLocation(Kiosk kiosk,Cargo cargo,int price)
        {
            var c = Config;
            var m = new ShiftModel(40,c,new ProductionLine(c.crusherRecipe));
            m.Add(cargo);
            m.Sell(false,kiosk);
            Assert.AreEqual(price,m.Cash);
            Assert.Zero(m.Count);
            foreach (Kiosk place in System.Enum.GetValues(typeof(Kiosk)))
                Assert.Less(m.Price(Cargo.Crate,place),c.factory.cratePrice);
        }
    }
}
