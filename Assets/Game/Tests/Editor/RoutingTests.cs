using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class RoutingTests
    {
        ShiftConfig config;
        Workshop workshop;
        ShiftModel model;

        [SetUp]
        public void Start()
        {
            config = AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset");
            model = new ShiftModel(40,config,new ProductionLine(config.crusherRecipe));
            model.Restore(new ShiftSnapshot { next = Upgrade.Complete, street = new bool[40],
                completed = config.district.quests.Length });
            workshop = new Workshop();
        }

        [Test]
        public void AutoTracksSeatsAndOnlyAcceptedOrders()
        {
            var p = config.playground;
            Assert.AreEqual(10,workshop.MissingPlastic(p,model));
            workshop.installed = p.seats;
            var f = workshop.factory;
            f.moldPaid = config.factory.moldCost;
            Assert.IsFalse(workshop.NeedsPlastic(p,model));
            f.delivery.Accept(config.delivery,true);
            Assert.AreEqual(50,workshop.MissingPlastic(p,model));
            f.delivery.loaded = 2;
            model.Add(Cargo.Crate);
            f.crates = 1;
            f.blocks = 1;
            workshop.blocks = 1;
            workshop.job = Cargo.Block;
            workshop.shipment = 3;
            Assert.AreEqual(1,workshop.MissingPlastic(p,model));
            workshop.flakes = 1;
            Assert.IsFalse(workshop.NeedsPlastic(p,model));
        }

        [Test]
        public void ForcedModePersistsAndControlsSales()
        {
            var p = config.playground;
            workshop.installed = p.seats;
            workshop.mode = PlasticMode.Produce;
            var restored = JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(workshop));
            model.Line.Restore(0,4,0);
            model.AdvanceProduction(3,restored.NeedsPlastic(p,model));
            Assert.AreEqual(4,model.Line.Output);
            restored.mode = PlasticMode.Sell;
            restored.installed = 0;
            model.AdvanceProduction(3,restored.NeedsPlastic(p,model));
            Assert.AreEqual(0,model.Line.Output);
            Assert.AreEqual(40,model.Cash);
        }

        [Test]
        public void RamCompressesOnlyWhileProducing()
        {
            var p = config.playground;
            var press = Object.Instantiate(p.pressView).GetComponent<HydraulicPress>();
            try
            {
                workshop.boxes = p.inputPerUnit;
                workshop.Tick(p,p.pressSeconds*press.bottom);
                press.Draw(workshop,p);
                Assert.IsTrue(press.paper.gameObject.activeSelf);
                Assert.IsFalse(press.plastic.gameObject.activeSelf);
                Assert.AreEqual(press.top-press.stroke,press.ram.localPosition.y,.001f);
                workshop.Tick(p,p.pressSeconds);
                press.Draw(workshop,p);
                Assert.IsFalse(press.paper.gameObject.activeSelf);
                Assert.AreEqual(press.top,press.ram.localPosition.y);
                Assert.AreEqual(1,workshop.bales);
            }
            finally { Object.DestroyImmediate(press.gameObject); }
        }
    }
}
