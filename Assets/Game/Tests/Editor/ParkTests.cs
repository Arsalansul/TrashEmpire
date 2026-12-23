using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TrashEmpire.Tests
{
    public class ParkTests
    {
        GameObject root;

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void RouteUnlocksVacuumThenFountainAndPersistsGlass()
        {
            root = new GameObject("Park test");
            var scene = root.AddComponent<CityShift>();
            scene.worker = new GameObject("Test actor").transform;
            scene.worker.SetParent(root.transform);
            scene.bottlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Plastic.prefab").transform;
            var config = AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset");
            var plan = config.park;
            var model = new ShiftModel(40, config, new ProductionLine(config.crusherRecipe));
            var park = new ParkSession(model, scene, plan);
            Assert.IsFalse(park.Open);
            model.Restore(new ShiftSnapshot { next = Upgrade.Complete, street = new bool[40], completed = config.district.quests.Length });
            park.Refresh();
            Assert.AreEqual(60, park.Total);
            void Move(Vector2 p) => scene.worker.position = new Vector3(p.x, .09f, p.y);
            Move(plan.terrace[0]);
            Assert.AreEqual(plan.terrace[0].x, park.Target().x, .01f);
            Assert.IsTrue(park.TryCollect(1));
            Assert.AreEqual(1, model.Count);
            Assert.AreEqual(1, park.Done);
            Assert.IsFalse(park.Vacuum);
            park.Restore(JsonUtility.FromJson<ParkState>(JsonUtility.ToJson(park.Capture())));
            foreach (var points in new[]{plan.terrace,plan.paths})
            {
                Assert.AreEqual(30, points.Length);
                for (int i = points == plan.terrace ? 1 : 0; i < points.Length; i++)
                {
                    Move(points[i]);
                    Assert.IsTrue(park.TryCollect(1));
                    if (model.Full) while (model.Count > 0) model.Sell(false);
                }
                Assert.IsTrue(park.Vacuum);
                park.Restore(JsonUtility.FromJson<ParkState>(JsonUtility.ToJson(park.Capture())));
            }
            Assert.AreEqual(60, park.Clean);
            Assert.IsFalse(park.Running);
            Move(plan.valve);
            park.Tick(.1f);
            Assert.IsTrue(park.Running);
            park.Tick(plan.glassDelay);
            Move(plan.recycling);
            Assert.IsTrue(park.TryCollect(1));
            Assert.IsFalse(model.Deposit());
            Assert.IsTrue(model.Capture().glass);
            var cash = model.Cash;
            model.Sell(false);
            Assert.AreEqual(cash + plan.glassPrice, model.Cash);
            Assert.AreEqual(plan.glassCapacity - 1, park.Capture().glass);
        }
    }
}
