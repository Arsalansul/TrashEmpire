using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class FactoryTests
    {
        FactoryPlan Plan => AssetDatabase.LoadAssetAtPath<FactoryPlan>("Assets/Game/Configs/Factory.asset");

        [Test]
        public void SaveMidBatchAndResumeBothMachines()
        {
            var p = Plan;
            var state = new Workshop { factory = new FactoryState {
                sortingPaid=p.sortingCost, moldPaid=p.moldCost, glass=10, blocks=5, transit=3, waypoint=2 } };
            state.factory.Advance(p,2);
            var snapshot = new ShiftSnapshot { workshop=state };
            var f = JsonUtility.FromJson<ShiftSnapshot>(JsonUtility.ToJson(snapshot)).workshop.factory;
            Assert.AreEqual(5,f.sorted);
            Assert.AreEqual(3,f.transit);
            Assert.AreEqual(2,f.waypoint);
            f.Advance(p,2);
            Assert.AreEqual(10,f.sorted);
            Assert.AreEqual(0,f.crates);
            f.Advance(p,2);
            Assert.AreEqual(1,f.crates);
            Assert.AreEqual(0,f.glass+f.blocks);
        }

        [Test]
        public void FullOutputsPauseUntilPickup()
        {
            var p = Plan;
            var f = new FactoryState { sortingPaid=p.sortingCost,moldPaid=p.moldCost,
                crates=p.capacity,sorted=p.SortedCapacity,glass=1,blocks=5 };
            Assert.IsFalse(f.Advance(p,60));
            Assert.AreEqual(6,f.glass+f.blocks);
            f.crates--;
            f.sorted--;
            f.Advance(p,6);
            Assert.AreEqual(1,f.made);
            Assert.AreEqual(0,f.glass+f.blocks);
        }

        [Test]
        public void MolderReservesOnlyMissingPlasticAfterCarousel()
        {
            var c = AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset");
            var m = new ShiftModel(40,c,new ProductionLine(c.crusherRecipe));
            var w = new Workshop { installed=c.playground.seats };
            Assert.IsFalse(w.NeedsPlastic(c.playground,m));
            w.factory.moldPaid = c.factory.moldCost;
            Assert.IsFalse(w.NeedsPlastic(c.playground,m));
            w.factory.delivery.Accept(c.delivery,true);
            w.factory.delivery.loaded = c.delivery.crates-1;
            Assert.IsTrue(w.NeedsPlastic(c.playground,m));
            w.factory.blocks=2;
            w.blocks=2;
            w.shipment=2;
            Assert.IsFalse(w.NeedsPlastic(c.playground,m));
        }
    }
}
