using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class PlaygroundTests
    {
        GameObject root;
        ShiftConfig Config => AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset");

        [TearDown]
        public void Cleanup() { if (root) Object.DestroyImmediate(root); }

        [Test]
        public void ResumePressWithPlasticPriority()
        {
            var p = Config.playground;
            var w = new Workshop { boxes = 10, flakes = 2 };
            w.Tick(p, .5f);
            w = JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(w));
            w.Tick(p, .5f);
            Assert.AreEqual(1, w.blocks);
            w.Tick(p, 5);
            Assert.AreEqual(5, w.bales);
            Assert.AreEqual(0, w.boxes + w.flakes);
        }

        [Test]
        public void RebuildCarouselWithTransportedPlastic()
        {
            root = new GameObject("Test");
            var city = root.AddComponent<CityShift>();
            city.worker = new GameObject("Worker").transform;
            city.worker.SetParent(root.transform);
            city.bottlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Plastic.prefab").transform;
            var c = Config;
            var p = c.playground;
            var m = new ShiftModel(40,c,new ProductionLine(c.crusherRecipe));
            m.Restore(new ShiftSnapshot { next = Upgrade.Complete, street = new bool[40], completed = c.district.quests.Length, cash = 1750 });
            var park = new ParkSession(m,city,c.park);
            var yard = new Playground(p,park,m,city);
            Assert.IsFalse(yard.Active);
            Assert.True(yard.RideView.gameObject.activeInHierarchy);
            Assert.False(yard.PressView.gameObject.activeInHierarchy);
            Assert.False(yard.TruckView.gameObject.activeInHierarchy);
            city.worker.position = new Vector3(-c.halfWidth,0,p.origin.z);
            int GroundBoxes() => System.Linq.Enumerable.Count(root.GetComponentsInChildren<Transform>(),
                t => t.name == p.cardboard.name + "(Clone)" && t.parent == yard.RideView.parent
                    && Mathf.Approximately(t.localPosition.y, p.floor));
            Assert.AreEqual(0,GroundBoxes());
            Assert.AreEqual("yard.unlock",yard.GateHint(out _));
            yard.Tick(p.liftSeconds);
            Assert.AreEqual(0,yard.State.Clean);
            Assert.Less(yard.Gates.Arm(0).forward.z,-.99f);
            park.Restore(new ParkState { running = true });
            yard.Refresh();
            Assert.IsNull(yard.GateHint(out _));
            Assert.AreEqual(yard.Total,GroundBoxes());
            Assert.Less(yard.Gates.Arm(1).forward.z,-.99f);
            yard.Tick(p.liftSeconds);
            Assert.Greater(yard.Gates.Arm(0).forward.y,.99f);
            Assert.IsFalse(yard.CanBuy(false));
            void Visit(Vector3 point,int ticks)
            {
                city.worker.position = p.origin + point;
                for(int i=0;i<ticks;i++) yard.Tick(.5f);
            }
            foreach (var point in p.litter)
            {
                Visit(new Vector3(point.x,0,point.y),1);
                if (m.Full) Visit(p.sale,m.Capacity);
            }
            Assert.AreEqual(80,yard.State.Clean);
            yard.Buy(false);
            yard.Buy(true);
            Assert.IsTrue(yard.Hired);
            yard.State.bales = 7;
            yard.Refresh();
            int VisibleBales() => System.Linq.Enumerable.Count(root.GetComponentsInChildren<Transform>(),
                t => t.name == p.bale.name + "(Clone)");
            Assert.AreEqual(7, VisibleBales());
            Visit(p.output,1);
            yard.Refresh();
            Assert.AreEqual(6, VisibleBales());
            Visit(p.output,6);
            Visit(p.sale,7);
            for(int i=0;i<10;i++)
            {
                m.Collect(false,false);
                Assert.IsTrue(m.Deposit());
            }
            for(int i=0;i<1000;i++)
            {
                yard.Tick(.1f);
                m.AdvanceProduction(.1f,yard.Reserve);
            }
            Assert.AreEqual(5,yard.State.blocks);
            var target = Vector3.zero;
            string hint = null;
            yard.GuideRepair(Vector3.zero,null,ref target,ref hint);
            Assert.AreEqual("yard.takeBlock",hint);
            Assert.AreEqual(p.origin+p.output,target);
            Visit(p.output,5);
            Assert.IsNull(m.SaleItem(Kiosk.Playground));
            yard.GuideRepair(Vector3.zero,null,ref target,ref hint);
            Assert.AreEqual("yard.fit",hint);
            Assert.AreEqual(p.origin+p.repair,target);
            Visit(p.repair,2);
            Assert.AreEqual(2,yard.State.installed);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            Assert.AreEqual(p.seats-2,yard.SeatsLeft);
            m.Add(Cargo.Block);
            Visit(p.repair,p.seats);
            Assert.AreEqual(1,m.Amount(Cargo.Block));
            Assert.Zero(yard.SeatsLeft);
            yard.Restore(JsonUtility.FromJson<Workshop>(JsonUtility.ToJson(yard.State)));
            Assert.IsTrue(yard.Finished);
            for (int i=1;i<=3;i++) Assert.Greater(yard.Gates.Arm(i).forward.y,.99f);
            Assert.AreEqual(0,GroundBoxes());

            // itch.io report: 79/80 boxes, all seats, five spare blocks and one box.
            for(int i=1;i<5;i++) m.Add(Cargo.Block);
            m.Add(Cargo.Cardboard);
            for(int i=0;i<p.litter.Length;i++){
                yard.State.cleared[i]=false;
                yard.Refresh();
                Visit(p.repair,1);
                if(yard.Finished){ m.Remove(Cargo.Cardboard); continue; }
                Assert.True(yard.CleanupNeeded);
                Assert.AreEqual(1,yard.BoxesLeft);
                Assert.AreEqual("yard.clean",yard.Goal);
                target=p.origin+p.sale;
                hint="trade.toYard";
                yard.GuideCleanup(ref target,ref hint);
                Assert.AreEqual("yard.collect",hint);
                var point=p.litter[i];
                Assert.AreEqual(p.origin+new Vector3(point.x,p.floor,point.y),target);
                Visit(new Vector3(point.x,c.groundHeight,point.y),1);
                Assert.True(yard.Finished,$"Unreachable box {i}");
                Assert.AreEqual(5,m.Amount(Cargo.Block));
                m.Remove(Cargo.Cardboard);
            }
        }
    }
}
